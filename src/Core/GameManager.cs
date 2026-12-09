using Godot;
using ChampionBoxing.Gameplay;
using ChampionBoxing.Network;

namespace ChampionBoxing.Core;

public partial class GameManager : Node
{
    public enum GameState
    {
        MainMenu,
        Lobby,
        Playing,
        Paused,
        GameOver
    }

    private GameState _currentState = GameState.MainMenu;
    private NetworkManager _networkManager = null!;

    public GameState CurrentState => _currentState;

    [Signal]
    public delegate void StateChangedEventHandler(GameState newState);

    public override void _Ready()
    {
        _networkManager = GetNode<NetworkManager>("/root/NetworkManager");
        _networkManager.ConnectionStateChanged += OnNetworkStateChanged;
        _networkManager.GameStart += OnGameStart;
        _networkManager.GameEnd += OnGameEnd;
    }

    public void HostGame(int port = 7777)
    {
        _networkManager.HostGame(port);
        SetState(GameState.Lobby);
    }

    public void JoinGame(string ip, int port = 7777)
    {
        _networkManager.JoinGame(ip, port);
    }

    public void StartGame()
    {
        _networkManager.RequestStartGame();
    }

    public void ReturnToMenu()
    {
        _networkManager.Disconnect();
        SetState(GameState.MainMenu);
    }

    public void QuitGame()
    {
        GetTree().Quit();
    }

    private void OnNetworkStateChanged(long state)
    {
        var netState = (NetworkManager.ConnectionState)state;
        if (netState == NetworkManager.ConnectionState.Connected && _currentState == GameState.Lobby)
        {
            // Stay in the lobby until the host starts the game.
        }
        else if (netState == NetworkManager.ConnectionState.Error)
        {
            SetState(GameState.MainMenu);
        }
    }

    private void OnGameStart()
    {
        SetState(GameState.Playing);
    }

    private void OnGameEnd(string winner)
    {
        SetState(GameState.GameOver);
    }

    private void SetState(GameState newState)
    {
        _currentState = newState;
        EmitSignal(SignalName.StateChanged, (int)newState);
    }
}
