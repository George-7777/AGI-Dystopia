using System;
using System.Collections.Generic;
using UnityEngine;

public class GameScreen : MonoBehaviour
{
    [SerializeField] private GameObject planeScreen;
    [field: SerializeField] public Vector3 leftBottomCorner { get; private set; } = new Vector3(-45, -45, 0);
    [field: SerializeField] public float width { get; private set; } = 90f;
    [field: SerializeField] public float height { get; private set; } = 90f;

    [field: SerializeField] public Rect figuresZone { get; private set; }
    [field: SerializeField] public float figuresDistance { get; private set; } = 1f;

    public Action screenOn;
    public Action screenOff;

    private void Awake()
    {
        if (planeScreen == null)
            planeScreen = gameObject;
    }

    public Vector3 GetFigureLocation(Vector2 position)
    {
        return new Vector3(position.x + figuresZone.xMin, position.y + figuresZone.yMin, planeScreen.transform.position.z - figuresDistance);
    }
    [ContextMenu("Включить экран")]
    public void ScreenOn()
    {
        screenOn?.Invoke();
    }

    [ContextMenu("Выключить экран")]
    public void ScreenOff()
    {
        screenOff?.Invoke();
    }

    // До системы переключения раунд/антракт
    private void Start()
    {
        ScreenOn();
    }

    public List<Vector2> GetFiguresPositions(int figuresCount) // TODO: добавить сложность и рандом
    {
        float stepX = figuresZone.width / figuresCount;

        List<Vector2> figuresPositions = new();

        for (int i = 0; i < figuresCount; i++)
        {
            figuresPositions.Add(new Vector2(stepX * i + stepX / 2, figuresZone.height / 2));
        }

        return figuresPositions;
    }
}
