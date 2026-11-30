using UnityEngine;

public abstract class Item : ScriptableObject
{
    [Header("Meta")]
    [SerializeField] private string _id;
    [SerializeField] private string _displayName;
    [SerializeField, TextArea(3, 10)] private string _description;
    [SerializeField] private Sprite _illustration;
    [SerializeField] private RaritySO _rarity;

    [Header("Visual")]
    [SerializeField] private GameObject _modelPrefab;
    [SerializeField] private string _soundId;

    [Header("Shop")]
    [SerializeField] private int _basePrice;

    public string Id => _id;
    public string DisplayName => _displayName;
    public string Description => _description;
    public Sprite Illustration => _illustration;
    public RaritySO Rarity => _rarity;
    public GameObject ModelPrefab => _modelPrefab;
    public int BasePrice => _basePrice;

    public string SoundId { get => _soundId; set => _soundId = value; }

    public abstract void Apply();
}
