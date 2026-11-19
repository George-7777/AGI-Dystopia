using System.Collections.Generic;
using UnityEngine;

public class Screen : MonoBehaviour
{
    [SerializeField] private Pointer cursor;
    [field: SerializeField] public Vector3 leftBottomCorner { get; private set; } = new Vector3(-45, -45, 0);
    [field: SerializeField] public float width { get; private set; } = 90f;
    [field: SerializeField] public float height { get; private set; } = 90f;

    [field: SerializeField] public Rect figuresZone { get; private set; }

    public void ScreenOn() {
        cursor.gameObject.SetActive(true);
    }

    public void ScreenOff() {
        cursor.gameObject.SetActive(false);
    }

    public List<Vector2> GetFiguresPositions(int figuresCount) // TODO: добавить сложность и рандом
    {
        float heightt = figuresZone.center.y;
        float stepX = figuresZone.width / figuresCount;

        List<Vector2> figuresPositions = new();

        for (int i = 0; i < figuresCount; i++)
        {
            figuresPositions.Add(new Vector2(figuresZone.xMin + stepX * i + stepX / 2 + width / 2, heightt + height / 2));
        }

        return figuresPositions;
    }

    // Тест
    private void Start()
    {
        ScreenOn();
    }
}
