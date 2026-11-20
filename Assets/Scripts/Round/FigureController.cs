using System;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

[Serializable]
public class FigureReference
{
    public Form form;
    public GameObject model;
}

public class FigureController : MonoBehaviour
{
    public event Action<FigureModel> figureClicked;

    [SerializeField] private bool specialFigure = false;
    [SerializeField] private FigureModel _figureModel;

    [SerializeField] private List<FigureReference> figureReferences = new List<FigureReference>();
    private Dictionary<Form, GameObject> _figureReferences = new Dictionary<Form, GameObject>();
    
    private Screen screen;

    void Awake()
    {
        screen = GetComponentInParent<Screen>();

        foreach (var figureReference in figureReferences)
        {
            figureReference.model.SetActive(false);
            _figureReferences[figureReference.form] = figureReference.model;
        }
    }

    public void SetModel(FigureModel figureModel)
    {
        _figureModel = figureModel;
        InitFigure();
    }

    public void InitFigure()
    {
        transform.position = screen.leftBottomCorner + new Vector3(_figureModel.position.x, _figureModel.position.y, 0);

        _figureReferences[_figureModel.Form].SetActive(true);
        Renderer rendererObj = _figureReferences[_figureModel.Form].GetComponent<Renderer>();
        if (rendererObj != null)
        {
            rendererObj.material.color = _figureModel.color;
        }
    }

    void Start()
    {
        if (specialFigure)
            InitFigure();
    }

    private void OnTriggerEnter(Collider other)
    {
        print("[FigureController]: touch by " + other.tag);
        if (other.CompareTag("Cursor"))
        {
            figureClicked.Invoke(_figureModel);
        }
    }
}
