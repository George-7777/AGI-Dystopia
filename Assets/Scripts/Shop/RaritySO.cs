using UnityEngine;

[CreateAssetMenu(menuName = "Shop/Rarity")]
public class RaritySO : ScriptableObject
{
    public string DisplayName;
    public Color FrameColor;
    public int DropWeight = 100; // влияет на шанс выпадения при генерации магазина случайным образом
}