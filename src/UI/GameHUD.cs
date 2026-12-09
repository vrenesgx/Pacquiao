using Godot;
using ChampionBoxing.Gameplay;
using ChampionBoxing.Network;
using ChampionBoxing.Core;

namespace ChampionBoxing.UI;

public partial class GameHUD : CanvasLayer
{
    private GameMode _gameMode = null!;
    private NetworkManager _networkManager = null!;
    private ProgressBar _player1HealthBar = null!;
    private ProgressBar _player1StaminaBar = null!;
    private Label _player1Name = null!;
    private ProgressBar _player2HealthBar = null!;
    private ProgressBar _player2StaminaBar = null!;
    private Label _player2Name = null!;
    private Label _timerLabel = null!;
    private Label _roundLabel = null!;

    private TouchScreenButton _moveStick = null!;
    private TouchScreenButton _blockButton = null!;
    private TouchScreenButton _dodgeButton = null!;
    private TouchScreenButton _lightPunchButton = null!;
    private TouchScreenButton _heavyPunchButton = null!;
    private Button _pauseButton = null!;
    private VBoxContainer _pauseMenu = null!;
    private Button _resumeButton = null!;
    private Button _quitButton = null!;

    private Vector2 _stickCenter;
    private bool _stickActive;

    public override void _Ready()
    {
        _gameMode = GetNode<GameMode>("/root/GameMode");
        _networkManager = GetNode<NetworkManager>("/root/NetworkManager");

        _player1HealthBar = GetNode<ProgressBar>("TopBar/Player1Panel/Player1HealthBG/Player1HealthBar");
        _player1StaminaBar = GetNode<ProgressBar>("TopBar/Player1Panel/Player1HealthBG/Player1StaminaBar");
        _player1Name = GetNode<Label>("TopBar/Player1Panel/Player1Name");
        _player2HealthBar = GetNode<ProgressBar>("TopBar/Player2Panel/Player2HealthBG/Player2HealthBar");
        _player2StaminaBar = GetNode<ProgressBar>("TopBar/Player2Panel/Player2HealthBG/Player2StaminaBar");
        _player2Name = GetNode<Label>("TopBar/Player2Panel/Player2Name");
        _timerLabel = GetNode<Label>("TopBar/TimerLabel");
        _roundLabel = GetNode<Label>("TopBar/RoundLabel");

        _moveStick = GetNode<TouchScreenButton>("BottomControls/LeftControls/MoveStick");
        _blockButton = GetNode<TouchScreenButton>("BottomControls/RightControls/ActionButtons/BlockButton");
        _dodgeButton = GetNode<TouchScreenButton>("BottomControls/RightControls/ActionButtons/DodgeButton");
        _lightPunchButton = GetNode<TouchScreenButton>("BottomControls/RightControls/PunchButtons/LightPunchButton");
        _heavyPunchButton = GetNode<TouchScreenButton>("BottomControls/RightControls/PunchButtons/HeavyPunchButton");
        _pauseButton = GetNode<Button>("PauseButton");
        _pauseMenu = GetNode<VBoxContainer>("PauseMenu");
        _resumeButton = GetNode<Button>("PauseMenu/ResumeButton");
        _quitButton = GetNode<Button>("PauseMenu/QuitButton");

        _pauseButton.Pressed += OnPausePressed;
        _resumeButton.Pressed += OnResumePressed;
        _quitButton.Pressed += OnQuitPressed;
        _blockButton.Pressed += () => Input.ActionPress("block");
        _blockButton.Released += () => Input.ActionRelease("block");
        _dodgeButton.Pressed += () => Input.ActionPress("dodge");
        _lightPunchButton.Pressed += () => Input.ActionPress("punch_light");
        _heavyPunchButton.Pressed += () => Input.ActionPress("punch_heavy");

        _gameMode.TimerUpdated += OnTimerUpdated;
        _gameMode.RoundStarted += OnRoundStarted;
        _gameMode.RoundEnded += OnRoundEnded;
        _gameMode.GameEnded += OnGameEnded;
        UpdatePlayerNames();
    }

    public override void _Process(double delta) => UpdateHealthBars();

    private void UpdatePlayerNames()
    {
        int index = 0;
        foreach (var kvp in _networkManager.Players)
        {
            if (index == 0) _player1Name.Text = kvp.Value.Name;
            else if (index == 1) _player2Name.Text = kvp.Value.Name;
            index++;
        }
    }

    private void UpdateHealthBars()
    {
        var local = GetLocalPlayer();
        var remote = GetRemotePlayer();
        if (local != null) { _player1HealthBar.Value = local.Data.Health; _player1StaminaBar.Value = local.Data.Stamina; }
        if (remote != null) { _player2HealthBar.Value = remote.Data.Health; _player2StaminaBar.Value = remote.Data.Stamina; }
    }

    private Player? GetLocalPlayer()
    {
        return GetNodeOrNull<Player>($"../Player_{_networkManager.LocalPeerId}");
    }

    private Player? GetRemotePlayer()
    {
        foreach (var kvp in _networkManager.Players)
        {
            if (kvp.Key != _networkManager.LocalPeerId)
                return GetNodeOrNull<Player>($"../Player_{kvp.Key}");
        }
        return null;
    }

    private void OnTimerUpdated(float time)
    {
        int minutes = Mathf.FloorToInt(time / 60);
        int seconds = Mathf.FloorToInt(time % 60);
        _timerLabel.Text = $"{minutes}:{seconds:D2}";
    }
    private void OnRoundStarted(int round) => _roundLabel.Text = $"ROUND {round} / 3";
    private void OnRoundEnded(int round, string winner) => _timerLabel.Text = $"ROUND {round} - {winner} WINS!";
    private void OnGameEnded(string winner)
    {
        _timerLabel.Text = $"{winner} WINS THE MATCH!";
        GetTree().CreateTimer(3.0).Timeout += () => GetTree().ChangeSceneToFile("res://scenes/GameOver.tscn");
    }
    private void OnPausePressed() { _pauseMenu.Visible = true; GetTree().Paused = true; }
    private void OnResumePressed() { _pauseMenu.Visible = false; GetTree().Paused = false; }
    private void OnQuitPressed()
    {
        GetTree().Paused = false;
        GetNode<GameManager>("/root/GameManager").ReturnToMenu();
    }
}
