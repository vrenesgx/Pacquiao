using System.Collections.Generic;
using Godot;
using ChampionBoxing.Network;

namespace ChampionBoxing.Gameplay;

public partial class GameMode : Node
{
    [Export] public int MaxRounds { get; set; } = 3;
    [Export] public float RoundTime { get; set; } = 90f;
    [Export] public PackedScene PlayerScene { get; set; } = null!;

    private NetworkManager _networkManager = null!;
    private Arena _arena = null!;
    private Player _localPlayer = null!;
    private Player _remotePlayer = null!;
    private int _currentRound = 1;
    private float _roundTimer;
    private bool _roundActive;
    private readonly Dictionary<long, Player> _players = new();

    [Signal] public delegate void RoundStartedEventHandler(int round);
    [Signal] public delegate void RoundEndedEventHandler(int round, string winner);
    [Signal] public delegate void GameEndedEventHandler(string winner);
    [Signal] public delegate void TimerUpdatedEventHandler(float timeRemaining);

    public override void _Ready()
    {
        _networkManager = GetNode<NetworkManager>("/root/NetworkManager");
        _arena = GetNode<Arena>("Arena");
        _networkManager.ConnectionStateChanged += OnConnectionStateChanged;
        _networkManager.PlayerDataReceived += OnPlayerDataReceived;
        _networkManager.GameStart += OnGameStart;
        _networkManager.GameEnd += OnGameEndReceived;
        _networkManager.PeerDisconnected += OnPeerDisconnected;
        _roundTimer = RoundTime;
    }

    public override void _Process(double delta)
    {
        if (!_roundActive) return;
        _roundTimer -= (float)delta;
        EmitSignal(SignalName.TimerUpdated, _roundTimer);
        if (_roundTimer <= 0) EndRound();
        SyncLocalPlayerData();
    }

    private void OnConnectionStateChanged(NetworkManager.ConnectionState state)
    {
        GD.Print($"Network state: {state}");
    }

    private void OnGameStart()
    {
        SpawnPlayers();
        StartRound();
    }

    private void OnGameEndReceived(string winnerId)
    {
        _roundActive = false;
        EmitSignal(SignalName.GameEnded, winnerId);
    }

    private void OnPeerDisconnected(long peerId)
    {
        if (_players.Remove(peerId, out var player)) player.QueueFree();
    }

    private void OnPlayerDataReceived(long peerId, PlayerData data)
    {
        if (!_players.TryGetValue(peerId, out var player) || player.IsLocalPlayer) return;
        player.GlobalPosition = data.Position;
        player.Velocity = data.Velocity;
        player.Data.Health = data.Health;
        player.Data.Stamina = data.Stamina;
        player.Data.IsBlocking = data.IsBlocking;
        player.Data.IsDodging = data.IsDodging;
        player.Data.CurrentAction = data.CurrentAction;
        player.Data.FacingDirection = data.FacingDirection;
        player.UpdateAnimation();
    }

    private void SpawnPlayers()
    {
        var localPeerId = _networkManager.LocalPeerId;
        var localData = new PlayerData
        {
            PeerId = localPeerId,
            Name = _networkManager.Players.TryGetValue(localPeerId, out var localNetworkData)
                ? localNetworkData.Name : "Player 1",
            Position = _arena.GetRandomSpawnPosition(0)
        };

        _localPlayer = PlayerScene.Instantiate<Player>();
        _localPlayer.Initialize(localData, true);
        _localPlayer.Name = $"Player_{localPeerId}";
        AddChild(_localPlayer);
        _players[localPeerId] = _localPlayer;

        if (_networkManager.Role == NetworkManager.GameRole.Host)
        {
            foreach (var kvp in _networkManager.Players)
            {
                if (kvp.Key != localPeerId) SpawnRemotePlayer(kvp.Key, kvp.Value);
            }
        }
    }

    private void SpawnRemotePlayer(long peerId, PlayerData data)
    {
        var playerData = data.Clone();
        playerData.Position = _arena.GetRandomSpawnPosition(_players.Count);
        var player = PlayerScene.Instantiate<Player>();
        player.Initialize(playerData, false);
        player.Name = $"Player_{peerId}";
        AddChild(player);
        _players[peerId] = player;
    }

    private void StartRound()
    {
        _roundActive = true;
        _roundTimer = RoundTime;
        EmitSignal(SignalName.RoundStarted, _currentRound);
    }

    private void EndRound()
    {
        _roundActive = false;
        string roundWinner = DetermineRoundWinner();
        _currentRound++;
        EmitSignal(SignalName.RoundEnded, _currentRound - 1, roundWinner);
        if (_currentRound > MaxRounds) EndGame();
        else GetTree().CreateTimer(3.0).Timeout += StartRound;
    }

    private string DetermineRoundWinner()
    {
        float localHealth = _localPlayer?.Data.Health ?? 0;
        float remoteHealth = 0;
        foreach (var kvp in _players)
        {
            if (kvp.Key != _networkManager.LocalPeerId)
            {
                remoteHealth = kvp.Value.Data.Health;
                break;
            }
        }
        if (localHealth > remoteHealth) return _localPlayer?.Data.Name ?? "Player";
        if (remoteHealth > localHealth) return "Opponent";
        return "Draw";
    }

    private void EndGame()
    {
        int localWins = _localPlayer.Data.RoundWins;
        int remoteWins = 0;
        foreach (var kvp in _players)
        {
            if (kvp.Key != _networkManager.LocalPeerId)
            {
                remoteWins = kvp.Value.Data.RoundWins;
                break;
            }
        }
        string winner = localWins > remoteWins ? _localPlayer.Data.Name : "Opponent";
        _networkManager.EndGame(winner);
        EmitSignal(SignalName.GameEnded, winner);
    }

    private void SyncLocalPlayerData()
    {
        if (_localPlayer == null) return;
        var data = _localPlayer.Data;
        data.Position = _localPlayer.GlobalPosition;
        data.Velocity = _localPlayer.Velocity;
        _networkManager.SendPlayerData(data);
    }

    public void OnPlayerDefeated(Player defeated)
    {
        if (defeated != _localPlayer) _localPlayer.Data.Score += 100;
    }
}
