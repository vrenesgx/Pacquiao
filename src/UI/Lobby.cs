using Godot;
using ChampionBoxing.Network;

namespace ChampionBoxing.UI;

public partial class Lobby : Control
{
    private Core.GameManager _gameManager = null!;
    private NetworkManager _networkManager = null!;

    private Label _statusLabel = null!;
    private VBoxContainer _playerList = null!;
    private Button _startButton = null!;
    private Button _backButton = null!;
    private HBoxContainer _player1Container = null!;
    private Label _player1Name = null!;
    private HBoxContainer _player2Container = null!;
    private Label _player2Name = null!;

    public override void _Ready()
    {
        _gameManager = GetNode<Core.GameManager>("/root/GameManager");
        _networkManager = GetNode<NetworkManager>("/root/NetworkManager");
        _statusLabel = GetNode<Label>("VBoxContainer/StatusLabel");
        _playerList = GetNode<VBoxContainer>("VBoxContainer/PlayerList");
        _startButton = GetNode<Button>("VBoxContainer/StartButton");
        _backButton = GetNode<Button>("VBoxContainer/BackButton");
        _player1Container = GetNode<HBoxContainer>("VBoxContainer/PlayerList/Player1");
        _player1Name = GetNode<Label>("VBoxContainer/PlayerList/Player1/Player1Name");
        _player2Container = GetNode<HBoxContainer>("VBoxContainer/PlayerList/Player2");
        _player2Name = GetNode<Label>("VBoxContainer/PlayerList/Player2/Player2Name");

        _startButton.Pressed += OnStartPressed;
        _backButton.Pressed += OnBackPressed;
        _networkManager.PeerConnected += OnPeerConnected;
        _networkManager.PeerDisconnected += OnPeerDisconnected;
        _networkManager.ConnectionStateChanged += OnNetworkStateChanged;
        UpdatePlayerList();
    }

    private void OnStartPressed() { if (_networkManager.Role == NetworkManager.GameRole.Host) _gameManager.StartGame(); }
    private void OnBackPressed() => _gameManager.ReturnToMenu();
    private void OnPeerConnected(long peerId) { UpdatePlayerList(); _startButton.Disabled = _networkManager.Players.Count < 2; }
    private void OnPeerDisconnected(long peerId) { UpdatePlayerList(); _startButton.Disabled = _networkManager.Players.Count < 2; }

    private void OnNetworkStateChanged(NetworkManager.ConnectionState state)
    {
        if (state == NetworkManager.ConnectionState.Disconnected)
            _gameManager.ReturnToMenu();
    }

    private void UpdatePlayerList()
    {
        int index = 0;
        foreach (var kvp in _networkManager.Players)
        {
            if (index == 0) { _player1Name.Text = $"{kvp.Value.Name} {(kvp.Key == 1 ? "(Host)" : "")}"; _player1Container.Visible = true; }
            else if (index == 1) { _player2Name.Text = kvp.Value.Name; _player2Container.Visible = true; }
            index++;
        }
        if (_networkManager.Players.Count < 2) _player2Container.Visible = false;
    }
}
