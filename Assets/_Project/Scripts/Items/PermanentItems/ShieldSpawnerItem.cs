using System.Collections;
using UnityEngine;
using Scripts.Health;
using Scripts.Items;
using Scripts.Items.PlayerItemManager;
using Scripts.Items.StatSystems;

public class ShieldSpawnerItem : Item
{
    [Header("Shield Spawner Settings")] public float baseCooldown = 10f;
    [Header("Stat Modifier")] public NumericStatModifier CooldownModifier;

    private ShieldController _shieldController;
    private int _id;

    private readonly NumericStatModifierSystem _shieldCooldownModifier = new();

    public NumericStatModifierSystem ShieldCooldownModifier => _shieldCooldownModifier;

    private void Start()
    {
        _shieldController = GetComponentInParent<ShieldController>();
        // The inventory registers the pick before creating its prefab. Only a different,
        // already active spawner can receive a duplicate's cooldown upgrade.
        var inventory = GetComponentInParent<PlayerInventory>();
        if (inventory)
        {
            foreach (var existing in inventory.GetComponentsInChildren<ShieldSpawnerItem>())
            {
                if (existing == this || existing._id != _id || !existing._shieldController) continue;
                existing.ShieldCooldownModifier.AddModifier(CooldownModifier);
                Destroy(gameObject);
                return;
            }
        }

        StartCoroutine(ShieldSpawnRoutine());
    }

    private IEnumerator ShieldSpawnRoutine()
    {
        while (true)
        {
            // Wait for cooldown
            yield return new WaitForSeconds(GetCurrentCooldown());

            // Check if we can spawn a shield
            if (_shieldController != null && _shieldController.Shields.Count < _shieldController.GetMaxShields())
            {
                SpawnShield();
            }
        }
    }

    private void SpawnShield()
    {
        if (_shieldController == null) return;

        _shieldController.AddShield();
        Debug.Log($"Shield spawned! Total shields: {_shieldController.Shields.Count}");
    }

    private float GetCurrentCooldown()
    {
        return _shieldCooldownModifier.Calculate(baseCooldown);
    }

    public override void InitItem(PlayerItemSO playerItemSO)
    {
        _id = playerItemSO.NumericId;
    }

    public GameObject GameObject => gameObject;
}
