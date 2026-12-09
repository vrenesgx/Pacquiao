using Godot;
using ChampionBoxing.Network;

namespace ChampionBoxing.Network;

[System.Serializable]
public partial class PlayerData : RefCounted
{
    public long PeerId { get; set; } = -1;
    public string Name { get; set; } = "Player";
    public int CharacterId { get; set; } = 0;
    public Vector2 Position { get; set; } = Vector2.Zero;
    public Vector2 Velocity { get; set; } = Vector2.Zero;
    public float Health { get; set; } = 100f;
    public float MaxHealth { get; set; } = 100f;
    public float Stamina { get; set; } = 100f;
    public float MaxStamina { get; set; } = 100f;
    public bool IsBlocking { get; set; } = false;
    public bool IsDodging { get; set; } = false;
    public int CurrentAction { get; set; } = 0;
    public int FacingDirection { get; set; } = 1;
    public int Score { get; set; } = 0;
    public int RoundWins { get; set; } = 0;

    public Godot.Collections.Dictionary ToDictionary()
    {
        return new Godot.Collections.Dictionary
        {
            { "PeerId", PeerId }, { "Name", Name }, { "CharacterId", CharacterId },
            { "Position", Position }, { "Velocity", Velocity },
            { "Health", Health }, { "MaxHealth", MaxHealth },
            { "Stamina", Stamina }, { "MaxStamina", MaxStamina },
            { "IsBlocking", IsBlocking }, { "IsDodging", IsDodging },
            { "CurrentAction", CurrentAction }, { "FacingDirection", FacingDirection },
            { "Score", Score }, { "RoundWins", RoundWins }
        };
    }

    public void FromDictionary(Godot.Collections.Dictionary dict)
    {
        if (dict.ContainsKey("PeerId")) PeerId = dict["PeerId"].AsInt64();
        if (dict.ContainsKey("Name")) Name = dict["Name"].AsString();
        if (dict.ContainsKey("CharacterId")) CharacterId = dict["CharacterId"].AsInt32();
        if (dict.ContainsKey("Position")) Position = dict["Position"].AsVector2();
        if (dict.ContainsKey("Velocity")) Velocity = dict["Velocity"].AsVector2();
        if (dict.ContainsKey("Health")) Health = dict["Health"].AsSingle();
        if (dict.ContainsKey("MaxHealth")) MaxHealth = dict["MaxHealth"].AsSingle();
        if (dict.ContainsKey("Stamina")) Stamina = dict["Stamina"].AsSingle();
        if (dict.ContainsKey("MaxStamina")) MaxStamina = dict["MaxStamina"].AsSingle();
        if (dict.ContainsKey("IsBlocking")) IsBlocking = dict["IsBlocking"].AsBool();
        if (dict.ContainsKey("IsDodging")) IsDodging = dict["IsDodging"].AsBool();
        if (dict.ContainsKey("CurrentAction")) CurrentAction = dict["CurrentAction"].AsInt32();
        if (dict.ContainsKey("FacingDirection")) FacingDirection = dict["FacingDirection"].AsInt32();
        if (dict.ContainsKey("Score")) Score = dict["Score"].AsInt32();
        if (dict.ContainsKey("RoundWins")) RoundWins = dict["RoundWins"].AsInt32();
    }

    public PlayerData Clone()
    {
        var clone = new PlayerData();
        clone.FromDictionary(ToDictionary());
        return clone;
    }
}
