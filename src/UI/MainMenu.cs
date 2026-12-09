using Godot;
using ChampionBoxing.Core;
using ChampionBoxing.Network;

namespace ChampionBoxing.UI;

public partial class MainMenu : Control
{
    private GameManager _gameManager = null!;
    private NetworkManager _networkManager = null!;
    private Button _hostButton = null!;
    private Button _joinButton = null!;
    private HBoxContainer _ipContainer = null!;
    private LineEdit _ipInput = null!;
    private Button _connectButton = null!;
    private Button _quitButton = null!;
    private Label _statusLabel = null!;

    public override void _Ready()
    {
        _gameManager = GetNode<GameManager>("/root/GameManager");
        _networkManager = GetNode<NetworkManager>("/root/NetworkManager");

        _hostButton = GetNode<Button>("VBoxContainer/HostButton");
        _joinButton = GetNode<Button>("VBoxContainer/JoinButton");
        _ipContainer = GetNode<HBoxContainer>("VBoxContainer/IPContainer");
        _ipInput = GetNode<LineEdit>("VBoxContainer/IPContainer/IPInput");
        _connectButton = GetNode<Button>("VBoxContainer/ConnectButton");
        _quitButton = GetNode<Button>("VBoxContainer/QuitButton");
        _statusLabel = GetNode<Label>("VBoxContainer/StatusLabel");

        _hostButton.Pressed += OnHostPressed;
        _joinButton.Pressed += OnJoinPressed;
        _connectButton.Pressed += OnConnectPressed;
        _quitButton.Pressed += OnQuitPressed;

        _gameManager.StateChanged += OnStateChanged;
        _networkManager.ConnectionStateChanged += OnNetworkStateChanged;
    }

    private void OnHostPressed()
    {
        _hostButton.Visible = false;
        _joinButton.Visible = false;
        _statusLabel.Text = "Starting server...";
        _gameManager.HostGame();
    }

    private void OnJoinPressed()
    {
        _hostButton.Visible = false;
        _joinButton.Visible = false;
        _ipContainer.Visible = true;
        _connectButton.Visible = true;
        _ipInput.GrabFocus();
    }

    private void OnConnectPressed()
    {
        string ip = _ipInput.Text.Trim();
        if (string.IsNullOrEmpty(ip))
        {
            _statusLabel.Text = "Please enter an IP address";
            return;
        }

        _statusLabel.Text = $"Connecting to {ip}...";
        _connectButton.Disabled = true;
        _gameManager.JoinGame(ip);
    }

    private void OnQuitPressed() => _gameManager.QuitGame();

    private void OnStateChanged(GameManager.GameState gameState)
    {
        switch (gameState)
        {
            case GameManager.GameState.Lobby:
                GetTree().ChangeSceneToFile("res://scenes/Lobby.tscn");
                break;
            case GameManager.GameState.MainMenu:
                ResetUI();
                break;
        }
    }

    private void OnNetworkStateChanged(NetworkManager.ConnectionState netState)
    {
        switch (netState)
        {
            case NetworkManager.ConnectionState.Connected:
                _statusLabel.Text = "Connected! Waiting for host...";
                _connectButton.Disabled = false;
                break;
            case NetworkManager.ConnectionState.Error:
                _statusLabel.Text = "Connection failed. Try again.";
                _connectButton.Disabled = false;
                break;
            case NetworkManager.ConnectionState.Disconnected:
                ResetUI();
                break;
        }
    }

    private void ResetUI()
    {
        _hostButton.Visible = true;
        _joinButton.Visible = true;
        _ipContainer.Visible = false;
        _connectButton.Visible = false;
        _connectButton.Disabled = false;
        _ipInput.Text = "";
        _statusLabel.Text = "";
    }
}
