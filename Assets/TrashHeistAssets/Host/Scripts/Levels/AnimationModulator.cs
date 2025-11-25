using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AnimationModulator : MonoBehaviour
{
    public bool cycleSprites;
    public Sprite[] spriteLibrary;
    public int numberOfSpritesToUse;
    public float pauseTimeBetweenSprites;

    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private List<Sprite> spritesBeingUsed = new List<Sprite>();

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        InitializeSpriteCycling();
    }

    private void InitializeSpriteCycling()
    {
        if (spriteRenderer == null)
        {
            Debug.LogError("Missing Sprite Renderer");
            return;
        }

        if (numberOfSpritesToUse > 0 && spriteLibrary.Length > 0)
        {
            PickRandomSprites();
            StartCoroutine(CycleSprites());
        }
    }

    private void PickRandomSprites()
    {
        spritesBeingUsed.Clear();

        // Safety check
        int maxAvailable = spriteLibrary.Length;
        if (numberOfSpritesToUse > maxAvailable)
        {
            Debug.LogWarning($"[AnimationModulator] Requested {numberOfSpritesToUse} unique sprites, but only {maxAvailable} available. Clamping to {maxAvailable}.");
            numberOfSpritesToUse = maxAvailable;
        }

        // Create a mutable list copy
        List<Sprite> pool = new List<Sprite>(spriteLibrary);

        for (int i = 0; i < numberOfSpritesToUse; i++)
        {
            int idx = Random.Range(0, pool.Count);
            spritesBeingUsed.Add(pool[idx]);
            pool.RemoveAt(idx);
        }
    }

    private IEnumerator CycleSprites()
    {
        while (true)
        {
            for (int i = 0; i < spritesBeingUsed.Count; i++)
            {
                spriteRenderer.sprite = spritesBeingUsed[i];
                yield return new WaitForSeconds(pauseTimeBetweenSprites);
            }
        }
    }

    private void SetRandomAnimationSpeed()
    {
        animator.speed = Random.Range(.9f, 1.1f);
    }
}
