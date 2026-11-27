using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// оркестрирует VFX-эффекты: по ключу из списка эффектов включает партикл,
// кидает событие EffectPlayed и включает
// пост-процессинг через PostProcessEffect
public class VFXManager : MonoBehaviour
{
    [Header("События")]
    [SerializeField] private RoundController roundController;
    [SerializeField] private string shockKey = "vfx.shock";

    [Header("Данные эффектов")]
    [SerializeField] private List<VFXEffectData> effects = new();

    [Header("Сервисы")]
    [SerializeField] private PostProcessEffect postProcess;

    public event Action<VFXEffectData> EffectPlayed;

    private readonly Dictionary<string, VFXEffectData> _effectsByKey = new();
    private Coroutine _disableVfxRoutine;

    private void Awake()
    {
        if (roundController == null)
            roundController = FindFirstObjectByType<RoundController>();

        if (postProcess == null)
            postProcess = GetComponent<PostProcessEffect>();

        BuildIndex();
    }

    private void OnEnable()
    {
        if (roundController == null)
            roundController = FindFirstObjectByType<RoundController>();

        if (roundController == null)
            return;

        roundController.ShockOccurred += OnShockOccurred;
    }

    private void OnDisable()
    {
        if (roundController != null)
            roundController.ShockOccurred -= OnShockOccurred;

        if (_disableVfxRoutine != null)
        {
            StopCoroutine(_disableVfxRoutine);
            _disableVfxRoutine = null;
        }
    }

    private void OnShockOccurred()
    {
        Play(shockKey);
    }

    public void Play(string key)
    {
        if (string.IsNullOrEmpty(key) || !_effectsByKey.TryGetValue(key, out VFXEffectData effect))
            return;

        PlayVfx(effect);
        EffectPlayed?.Invoke(effect);

        if (postProcess != null)
            postProcess.Play(effect.PostProcess);
    }

    private void PlayVfx(VFXEffectData effect)
    {
        if (effect.Vfx == null)
            return;

        if (effect.Vfx.scene.IsValid())
        {
            effect.Vfx.SetActive(true);
            RestartParticles(effect.Vfx);

            if (_disableVfxRoutine != null)
                StopCoroutine(_disableVfxRoutine);

            _disableVfxRoutine = StartCoroutine(DisableVfxAfter(effect.Vfx, effect.Lifetime));
        }
        else
        {
            GameObject instance = Instantiate(effect.Vfx);
            RestartParticles(instance);
            Destroy(instance, effect.Lifetime);
        }
    }

    private static void RestartParticles(GameObject vfx)
    {
        ParticleSystem[] systems = vfx.GetComponentsInChildren<ParticleSystem>(true);
        for (int i = 0; i < systems.Length; i++)
        {
            systems[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            systems[i].Play(true);
        }
    }

    private IEnumerator DisableVfxAfter(GameObject vfx, float lifetime)
    {
        yield return new WaitForSeconds(lifetime);

        vfx.GetComponent<ParticleSystem>().Stop(true);

        _disableVfxRoutine = null;
    }

    private void BuildIndex()
    {
        _effectsByKey.Clear();

        for (int i = 0; i < effects.Count; i++)
        {
            VFXEffectData effect = effects[i];
            if (effect != null && !string.IsNullOrEmpty(effect.Key))
                _effectsByKey[effect.Key] = effect;
        }
    }
}
