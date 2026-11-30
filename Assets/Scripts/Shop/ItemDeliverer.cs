using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Доставляет купленные предметы: спавнит модель в трубе (itemsSpawn)
// и плавно роняет её на поверхность стола с ускорением, вращением и лёгким подскоком.
// Движение детерминированное (корутина), т.к. у моделей предметов Rigidbody нет.
public sealed class ItemDeliverer : MonoBehaviour
{
    [Header("Ссылки (пустые — резолвятся из сцены)")]
    [SerializeField] private ShopController shopController;
    [SerializeField] private Transform spawnPoint;

    [Header("Приземление")]
    [Tooltip("Мировая высота поверхности стола. 0 — вычислить по границам объекта «переворачивающийся стол».")]
    [SerializeField] private float manualLandingY;
    [Tooltip("Имя объекта стола для авторасчёта высоты приземления.")]
    [SerializeField] private string tableName = "переворачивающийся стол";
    [Tooltip("Имя точки спавна внутри трубы.")]
    [SerializeField] private string spawnName = "itemsSpawn";

    [Header("Размер")]
    [Tooltip("Доля от внутреннего диаметра трубы: максимальный габарит модели станет равен диаметр × fit.")]
    [SerializeField, Range(0.1f, 1f)] private float fit = 0.6f;
    [Tooltip("Внутренний диаметр трубы в мировых единицах. 0 — вычислить по границам объекта трубы (самая узкая поперечная ось).")]
    [SerializeField] private float pipeDiameter;
    [Tooltip("Имя объекта трубы для авторасчёта диаметра.")]
    [SerializeField] private string pipeName = "трубаNEW";

    [Header("Падение")]
    [Tooltip("Максимальное ускорение падения, мировых единиц/с².")]
    [SerializeField, Min(0.1f)] private float gravity = 14f;
    [Tooltip("Длительность падения, с (если расчёт по гравитации даёт больше — ограничивается этим значением).")]
    [SerializeField, Min(0.1f)] private float maxFallDuration = 0.8f;
    [Tooltip("Высота подскока при приземлении — доля от глубины падения.")]
    [SerializeField, Range(0f, 0.5f)] private float bounceFraction = 0.2f;
    [Tooltip("Скорость вращения вокруг вертикали при падении, град/с.")]
    [SerializeField, Min(0f)] private float spinSpeed = 160f;

    private readonly List<Coroutine> _deliveries = new List<Coroutine>();
    private readonly List<GameObject> _delivered = new List<GameObject>();

    private void Awake()
    {
        ResolveReferences();
    }

    private void OnEnable()
    {
        ResolveReferences();

        if (shopController != null)
        {
            shopController.ItemPurchased += OnItemPurchased;
            shopController.Closed += OnShopClosed;
        }
        else
        {
            Debug.LogWarning("[Items] ItemDeliverer: ShopController не найден в сцене", this);
        }
    }

    private void OnDisable()
    {
        if (shopController != null)
        {
            shopController.ItemPurchased -= OnItemPurchased;
            shopController.Closed -= OnShopClosed;
        }

        StopAllDeliveries();
    }

    // Подписка на покупку: спавним модель в трубе и запускаем падение.
    private void OnItemPurchased(Item item)
    {
        if (item == null || spawnPoint == null)
            return;

        if (item.ModelPrefab == null)
        {
            // У предметов на диске модель задана; сюда попадаем только для «голых» ассетов.
            Debug.LogWarning($"[Items] У предмета {item.name} не задан ModelPrefab — доставлять нечего", this);
            return;
        }

        GameObject view = Instantiate(item.ModelPrefab, spawnPoint.position, Quaternion.identity);
        ApplyFit(view);
        _delivered.Add(view);
        _deliveries.Add(StartCoroutine(DeliverRoutine(view)));
    }

    // При закрытии магазина убираем все доставленные предметы со стола.
    private void OnShopClosed()
    {
        StopAllDeliveries();

        foreach (GameObject view in _delivered)
        {
            if (view != null)
                Destroy(view);
        }

        _delivered.Clear();
    }

    private void StopAllDeliveries()
    {
        foreach (Coroutine routine in _deliveries)
        {
            if (routine != null)
                StopCoroutine(routine);
        }

        _deliveries.Clear();
    }

    private void ResolveReferences()
    {
        if (shopController == null)
            shopController = FindFirstObjectByType<ShopController>();

        if (spawnPoint == null)
        {
            GameObject spawn = GameObject.Find(spawnName);
            if (spawn != null)
                spawnPoint = spawn.transform;
            else
                Debug.LogWarning($"[Items] ItemDeliverer: точка спавна «{spawnName}» не найдена в сцене", this);
        }
    }

    // Падение: разгон по гравитации до поверхности стола, подскок, остановка.
    private IEnumerator DeliverRoutine(GameObject view)
    {
        float landingY = GetLandingY();

        // отступ от пивота модели до её нижней точки, чтобы поставить её на поверхность
        float pivotOffset = GetPivotToBottom(view);
        float startY = view.transform.position.y;
        float targetY = landingY + pivotOffset;
        float drop = startY - targetY;

        if (drop <= 0.01f)
        {
            // спавн уже ниже стола — просто ставим на поверхность
            view.transform.position = new Vector3(view.transform.position.x, targetY, view.transform.position.z);
            yield break;
        }

        // время падения из высоты и ускорения: h = g·t²/2, ограничиваем сверху
        float fallTime = Mathf.Min(Mathf.Sqrt(2f * drop / gravity), maxFallDuration);
        float spin = (Random.value > 0.5f ? 1f : -1f) * spinSpeed;
        float elapsed = 0f;

        while (elapsed < fallTime)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Min(elapsed, fallTime);
            // равномерно-ускоренное движение: пройденный путь масштабируем в [-drop, 0]
            float fallen = drop * (t * t) / (fallTime * fallTime);
            view.transform.position = new Vector3(view.transform.position.x, startY - fallen, view.transform.position.z);
            view.transform.Rotate(0f, spin * Time.deltaTime, 0f);
            yield return null;
        }

        view.transform.position = new Vector3(view.transform.position.x, targetY, view.transform.position.z);

        // лёгкий подскок: половинка синуса вверх-вниз
        float bounceHeight = Mathf.Min(0.35f, drop * bounceFraction);
        if (bounceHeight > 0.01f)
        {
            const float bounceDuration = 0.3f;
            float bounceTime = 0f;

            while (bounceTime < bounceDuration)
            {
                bounceTime += Time.deltaTime;
                float t = Mathf.Min(bounceTime / bounceDuration, 1f);
                view.transform.position = new Vector3(
                    view.transform.position.x,
                    targetY + Mathf.Sin(Mathf.PI * t) * bounceHeight,
                    view.transform.position.z);
                yield return null;
            }
        }

        view.transform.position = new Vector3(view.transform.position.x, targetY, view.transform.position.z);
    }

    // Приводит максимальный габарит модели к диаметру трубы × fit (масштабируется корень инстанса).
    private void ApplyFit(GameObject view)
    {
        float target = (pipeDiameter > 0f ? pipeDiameter : ResolvePipeDiameter()) * fit;
        if (target <= 0f)
            return;

        float maxDim = GetMaxDimension(view);
        if (maxDim <= 0.0001f)
            return;

        float scale = target / maxDim;
        // масштабируем корень равномерно; посадка по bounds ниже учитывает уже новый размер
        view.transform.localScale = view.transform.localScale * scale;
    }

    // Диаметр трубы: самая узкая поперечная ось границ трубы (исключаем самую длинную — ось трубы).
    private float ResolvePipeDiameter()
    {
        GameObject pipe = GameObject.Find(pipeName);
        if (pipe == null)
        {
            Debug.LogWarning($"[Items] ItemDeliverer: труба «{pipeName}» не найдена — авторазмер отключён", this);
            return 0f;
        }

        Vector3 size = Vector3.zero;
        bool hasRenderer = false;
        foreach (Renderer renderer in pipe.GetComponentsInChildren<Renderer>(true))
        {
            hasRenderer = true;
            size = Vector3.Max(size, renderer.bounds.size);
        }

        if (!hasRenderer)
            return 0f;

        // самая длинная ось — ось трубы, диаметр = минимум из двух оставшихся
        float maxAxis = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
        float diameter = float.MaxValue;
        if (size.x != maxAxis) diameter = Mathf.Min(diameter, size.x);
        if (size.y != maxAxis) diameter = Mathf.Min(diameter, size.y);
        if (size.z != maxAxis) diameter = Mathf.Min(diameter, size.z);
        return diameter == float.MaxValue ? maxAxis : diameter;
    }

    // Максимальный габарит модели по мировым границам.
    private float GetMaxDimension(GameObject view)
    {
        float max = 0f;
        foreach (Renderer renderer in view.GetComponentsInChildren<Renderer>(true))
        {
            Vector3 size = renderer.bounds.size;
            max = Mathf.Max(max, Mathf.Max(size.x, Mathf.Max(size.y, size.z)));
        }

        return max;
    }

    // Высота поверхности стола: максимум по верхним границам всех рендереров стола.
    private float GetLandingY()
    {
        if (manualLandingY != 0f)
            return manualLandingY;

        GameObject table = GameObject.Find(tableName);
        if (table == null)
        {
            Debug.LogWarning($"[Items] ItemDeliverer: стол «{tableName}» не найден, приземление по точке спавна", this);
            return spawnPoint != null ? spawnPoint.position.y : 0f;
        }

        float top = float.MinValue;
        foreach (Renderer renderer in table.GetComponentsInChildren<Renderer>(true))
            top = Mathf.Max(top, renderer.bounds.max.y);

        return top;
    }

    // Расстояние от пивота модели до её нижней точки по мировым границам.
    private float GetPivotToBottom(GameObject view)
    {
        float bottom = float.MaxValue;
        bool hasRenderer = false;

        foreach (Renderer renderer in view.GetComponentsInChildren<Renderer>(true))
        {
            hasRenderer = true;
            bottom = Mathf.Min(bottom, renderer.bounds.min.y);
        }

        return hasRenderer ? view.transform.position.y - bottom : 0.15f;
    }
}
