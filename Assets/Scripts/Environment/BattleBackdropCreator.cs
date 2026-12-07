using System;
using UnityEngine;

public sealed class BattleBackdropCreator : MonoBehaviour
{
    [Serializable]
    private sealed class BackdropEntry
    {
        [Min(1)] public int id = 1;
        public GameObject prefab;
        public bool hideDefaultGround;
        public bool overrideLighting;
        [Min(0)] public float keyLightMultiplier = 1f;
        [Range(0, 1)] public float reflectionIntensity = 1f;
        public bool fogEnabled;
        public Color fogColor = Color.gray;
        [Min(0)] public float fogDensity = .01f;
    }

    [SerializeField] private Renderer defaultGround;
    [SerializeField] private Light battleKey;
    [SerializeField] private BackdropEntry[] backdrops = Array.Empty<BackdropEntry>();

    private void Start()
    {
        int id = FieldBattleContext.BattleBackdropId;
        if (!FieldBattleContext.HasFieldReturnData || id == 0)
            return;

        foreach (var entry in backdrops)
        {
            if (entry == null || entry.id != id || !entry.prefab)
                continue;

            Instantiate(entry.prefab, Vector3.zero, Quaternion.identity);
            if (entry.hideDefaultGround && defaultGround)
                defaultGround.enabled = false;
            if (entry.overrideLighting)
                ApplyLighting(entry);
            return;
        }

        Debug.LogWarning($"[BattleBackdropCreator] No backdrop prefab for ID {id}. Keeping the default backdrop.", this);
    }

    private void ApplyLighting(BackdropEntry entry)
    {
        if (battleKey) battleKey.intensity *= entry.keyLightMultiplier;
        RenderSettings.reflectionIntensity = entry.reflectionIntensity;
        RenderSettings.fog = entry.fogEnabled;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = entry.fogColor;
        RenderSettings.fogDensity = entry.fogDensity;
    }
}
