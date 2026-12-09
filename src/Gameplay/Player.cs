using System;
using Godot;

namespace ChampionBoxing.Gameplay;

public partial class Player : CharacterBody2D
{
    [Export] public float MoveSpeed { get; set; } = 300f;
    [Export] public float JumpForce { get; set; } = 500f;
    [Export] public float Gravity { get; set; } = 1200f;
    [Export] public float LightPunchDamage { get; set; } = 10f;
    [Export] public float HeavyPunchDamage { get; set; } = 25f;
    [Export] public float BlockReduction { get; set; } = 0.5f;
    [Export] public float StaminaCostLight { get; set; } = 5f;
    [Export] public float StaminaCostHeavy { get; set; } = 15f;
    [Export] public float StaminaCostBlock { get; set; } = 2f;
    [Export] public float StaminaCostDodge { get; set; } = 20f;
    [Export] public float StaminaRegen { get; set; } = 10f;
    [Export] public float HitStunDuration { get; set; } = 0.3f;
    [Export] public float DodgeInvulnDuration { get; set; } = 0.5f;

    public Network.PlayerData Data { get; private set; } = new();
    public bool IsLocalPlayer { get; set; }
    public bool IsInvulnerable { get; private set; }

    private AnimatedSprite2D _sprite = null!;
    private CollisionShape2D _hitbox = null!;
    private Area2D _hurtbox = null!;
    private Godot.Timer _hitStunTimer = null!;
    private Godot.Timer _dodgeTimer = null!;
    private Godot.Timer _attackCooldownTimer = null!;
    private bool _isAttacking;
    private float _attackCooldown;

    public override void _Ready()
    {
        _sprite = GetNode<AnimatedSprite2D>("AnimatedSprite2D");
        _hitbox = GetNode<CollisionShape2D>("Hitbox/CollisionShape2D");
        _hurtbox = GetNode<Area2D>("Hurtbox");

        _hitStunTimer = CreateTimer(HitStunDuration, OnHitStunEnd);
        _dodgeTimer = CreateTimer(DodgeInvulnDuration, OnDodgeEnd);
        _attackCooldownTimer = CreateTimer(0, OnAttackCooldownEnd);
        _hurtbox.AreaEntered += OnHurtboxEntered;

        if (!IsLocalPlayer)
        {
            SetProcess(false);
            SetPhysicsProcess(false);
        }
    }

    private Godot.Timer CreateTimer(float waitTime, Action callback)
    {
        var timer = new Godot.Timer { OneShot = true, WaitTime = waitTime };
        timer.Timeout += callback;
        AddChild(timer);
        return timer;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!IsLocalPlayer) return;
        HandleInput(delta);
        HandleStaminaRegen(delta);
        HandleAttackCooldown(delta);
        MoveAndSlide();
    }

    private void HandleInput(double delta)
    {
        var velocity = Velocity;
        var inputDir = Input.GetVector("move_left", "move_right", "move_up", "move_down");
        if (!_hitStunTimer.IsStopped() || _isAttacking) inputDir = Vector2.Zero;
        velocity.X = inputDir.X * MoveSpeed;
        if (Input.IsActionJustPressed("move_up") && IsOnFloor()) velocity.Y = -JumpForce;
        velocity.Y += Gravity * (float)delta;

        if (Input.IsActionJustPressed("punch_light") && CanAttack()) StartAttack(AttackType.Light);
        else if (Input.IsActionJustPressed("punch_heavy") && CanAttack()) StartAttack(AttackType.Heavy);

        Data.IsBlocking = Input.IsActionPressed("block");
        Data.IsDodging = Input.IsActionJustPressed("dodge");
        if (Data.IsDodging && Data.Stamina >= StaminaCostDodge) StartDodge();

        if (Data.IsBlocking)
        {
            Data.Stamina = Mathf.Max(0, Data.Stamina - StaminaCostBlock * (float)delta);
            if (Data.Stamina <= 0) Data.IsBlocking = false;
        }

        Data.Position = GlobalPosition;
        Data.Velocity = velocity;
        Data.FacingDirection = velocity.X > 0 ? 1 : velocity.X < 0 ? -1 : Data.FacingDirection;
        Velocity = velocity;
        UpdateAnimation();
    }

    private bool CanAttack() => _attackCooldown <= 0 && !_isAttacking && Data.Stamina > 0 && _hitStunTimer.IsStopped();

    private void StartAttack(AttackType type)
    {
        _isAttacking = true;
        _attackCooldown = type == AttackType.Light ? 0.4f : 0.8f;
        _attackCooldownTimer.WaitTime = _attackCooldown;
        _attackCooldownTimer.Start();
        Data.CurrentAction = type == AttackType.Light ? 1 : 2;
        Data.Stamina = Mathf.Max(0, Data.Stamina - (type == AttackType.Light ? StaminaCostLight : StaminaCostHeavy));

        _hitbox.Disabled = false;
        var timer = CreateTimer(0.15f, () => _hitbox.Disabled = true);
        timer.Start();
    }

    private void OnAttackCooldownEnd() { _isAttacking = false; _attackCooldown = 0; Data.CurrentAction = 0; }
    private void StartDodge()
    {
        Data.Stamina -= StaminaCostDodge;
        IsInvulnerable = true;
        _dodgeTimer.Start();
        Data.CurrentAction = 4;
        var velocity = Velocity;
        velocity.X = Data.FacingDirection * MoveSpeed * 2;
        Velocity = velocity;
    }
    private void OnDodgeEnd() { IsInvulnerable = false; Data.CurrentAction = 0; }

    private void OnHurtboxEntered(Area2D area)
    {
        if (area.GetParent() is Player attacker && attacker != this) TakeDamage(attacker);
    }

    public void TakeDamage(Player attacker)
    {
        if (IsInvulnerable || !_hitStunTimer.IsStopped()) return;
        float damage = attacker.Data.CurrentAction == 2 ? HeavyPunchDamage : LightPunchDamage;
        if (Data.IsBlocking) damage *= BlockReduction;
        Data.Health = Mathf.Max(0, Data.Health - damage);
        _hitStunTimer.Start();
        Data.CurrentAction = 0;
        _isAttacking = false;
        Velocity = new Vector2(attacker.Data.FacingDirection * 200, -100);
        if (Data.Health <= 0) GetTree().CallGroup("GameMode", "OnPlayerDefeated", this);
    }

    private void OnHitStunEnd() => Data.CurrentAction = 0;

    private void HandleStaminaRegen(double delta)
    {
        if (!Data.IsBlocking && !Data.IsDodging && Data.Stamina < Data.MaxStamina)
            Data.Stamina = Mathf.Min(Data.MaxStamina, Data.Stamina + StaminaRegen * (float)delta);
    }

    private void HandleAttackCooldown(double delta)
    {
        if (_attackCooldown > 0) _attackCooldown -= (float)delta;
    }

    public void UpdateAnimation()
    {
        if (_sprite?.SpriteFrames == null) return;
        string anim = "idle";
        if (!_hitStunTimer.IsStopped()) anim = "hurt";
        else if (Data.IsDodging || IsInvulnerable) anim = "dodge";
        else if (Data.IsBlocking) anim = "block";
        else if (_isAttacking) anim = Data.CurrentAction == 2 ? "heavy_punch" : "light_punch";
        else if (Velocity.X != 0) anim = "walk";
        else if (!IsOnFloor()) anim = Velocity.Y < 0 ? "jump" : "fall";
        if (_sprite.SpriteFrames.HasAnimation(anim)) _sprite.Play(anim);
        _sprite.FlipH = Data.FacingDirection < 0;
    }

    public void Initialize(Network.PlayerData data, bool isLocal)
    {
        Data = data.Clone();
        IsLocalPlayer = isLocal;
        GlobalPosition = Data.Position;
        Name = Data.Name;
    }

    public enum AttackType { Light, Heavy }
}
