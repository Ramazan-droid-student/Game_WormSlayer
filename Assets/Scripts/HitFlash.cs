using System.Collections;
using UnityEngine;

public class HitFlash : MonoBehaviour
{
    [Tooltip("Материал на основе Shader Graph (SG_HitFlash)")]
    [SerializeField] private Material flashMaterial;
    [SerializeField] private Color flashColor = Color.white;
    [SerializeField] private float duration = 0.1f;

    private static readonly int FlashAmountId = Shader.PropertyToID("_FlashAmount");
    private static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");

    private SpriteRenderer sr;
    private MaterialPropertyBlock block;
    private Coroutine routine;

    private void Awake()
    {
        sr = GetComponentInChildren<SpriteRenderer>();
        block = new MaterialPropertyBlock();
        if (sr != null && flashMaterial != null) sr.sharedMaterial = flashMaterial;
    }

    public void Flash()
    {
        if (sr == null || !isActiveAndEnabled) return;
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(FlashRoutine());
    }

    private IEnumerator FlashRoutine()
    {
        SetAmount(1f);
        yield return new WaitForSecondsRealtime(duration);  
        SetAmount(0f);
        routine = null;
    }

    private void SetAmount(float amount)
    {
        sr.GetPropertyBlock(block);          
        block.SetFloat(FlashAmountId, amount);
        block.SetColor(FlashColorId, flashColor);
        sr.SetPropertyBlock(block);
    }

    private void OnDisable()
    {
        if (sr != null) SetAmount(0f);       
    }
}