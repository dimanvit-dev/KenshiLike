using UnityEngine;

/// <summary>T-383 (HB23): драйвер вращений столбов света над лутом.</summary>
public class LootBeamDriver : MonoBehaviour
{
    private void Update()
    {
        LootBeam.TickBeams(Time.deltaTime);
    }
}