using System;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class HealthComponent : MonoBehaviour
{
    [SerializeField, Min(1)] int max = 100;
    [SerializeField, Min(0)] int current = 100;
    public int Max => max;
    public int Current => current;
    public bool IsDead => current <= 0;
    public event Action<HealthComponent> Changed;
    public event Action<HealthComponent> Died;

    void Awake()
    {
        max = Mathf.Max(1, max);
        current = Mathf.Clamp(current, 0, max);
    }

    public void SetMax(int value)
    {
        max = Mathf.Max(1, value);
        current = Mathf.Clamp(current, 0, max);
        Changed?.Invoke(this);
    }

    public void Restore(int value)
    {
        int before = current;
        current = Mathf.Clamp(value, 0, max);
        Changed?.Invoke(this);
        if (before > 0 && current == 0) Died?.Invoke(this);
    }

    public bool ApplyDamage(int damage)
    {
        if (damage <= 0 || current <= 0) return false;
        int before = current;
        current = damage >= current ? 0 : current - damage;
        Changed?.Invoke(this);
        if (before > 0 && current == 0) Died?.Invoke(this);
        return true;
    }
}
