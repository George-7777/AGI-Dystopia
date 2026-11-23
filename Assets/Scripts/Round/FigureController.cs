using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class FigureReference
{
    public Form form;
    public GameObject model;
}

// отображение фигуры: выбор модели по форме, цвет и событие касания
public sealed class FigureController : MonoBehaviour
{
    [SerializeField] private bool _specialFigure;
    [SerializeField] private FigureModel _figureModel;
    [SerializeField] private List<FigureReference> _figureReferences = new();

    private readonly Dictionary<Form, GameObject> _references = new();
    private GameScreen _screen;
    private GameObject _activeModel;

    public FigureModel Model => _figureModel;

    public event Action<FigureModel> Touched;

    private void Awake()
    {
        _screen = GetComponentInParent<GameScreen>();

        for (int i = 0; i < _figureReferences.Count; i++)
        {
            FigureReference reference = _figureReferences[i];
            if (reference?.model == null)
                continue;

            reference.model.SetActive(false);
            _references[reference.form] = reference.model;
        }
    }

    private void Start()
    {
        if (_specialFigure && _figureModel != null)
            InitFigure();
    }

    public void SetModel(FigureModel figureModel)
    {
        _figureModel = figureModel;
        if (_figureModel != null)
            InitFigure();
    }

    private void InitFigure()
    {
        if (_figureModel == null)
            return;

        if (_screen == null)
            _screen = GetComponentInParent<GameScreen>();

        if (_screen != null)
            transform.position = _screen.GetFigureLocation(_figureModel.position);

        if (!_references.TryGetValue(_figureModel.form, out GameObject model) || model == null)
        {
            Debug.LogError($"[Figure] Нет модели для формы {_figureModel.form}", this);
            return;
        }

        if (_activeModel != null)
            _activeModel.SetActive(false);

        _activeModel = model;
        _activeModel.SetActive(true);

        if (_activeModel.TryGetComponent(out Renderer rendererObj))
            rendererObj.material.color = _figureModel.color;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Cursor"))
            Touched?.Invoke(_figureModel);
    }
}
