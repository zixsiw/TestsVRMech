using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using System.Collections.Generic;
using UnityEngine.Events;

public class SpellCaster : MonoBehaviour
{
    [Header("Заклинания")]
    public SpellData[] spells;

    [Header("Визуал")]
    public TrailRenderer magicTrail;
    public ParticleSystem castEffect;

    [Header("Голос (опционально)")]
    public string[] voiceKeywords = { "огонь", "вода", "лед", "щит" };

    // Состояние
    private bool isDrawing = false;
    private List<Vector3> gesturePoints = new List<Vector3>();
    private Vector3 startPos;
    private ActionBasedController controller;

    // События
    public UnityEvent<string> OnSpellCast;

    void Start()
    {
        controller = GetComponent<ActionBasedController>();
        if (magicTrail != null)
            magicTrail.enabled = false;
    }

    void Update()
    {
        if (controller == null) return;

        // Проверяем триггер (Select)
        float triggerValue = controller.selectActionValue.action.ReadValue<float>();
        if (triggerValue > 0.5f && !isDrawing)
            StartGesture();
        else if (triggerValue < 0.5f && isDrawing)
            EndGesture();

        // Записываем точки во время рисования
        if (isDrawing)
        {
            gesturePoints.Add(transform.position);
        }
    }

    void StartGesture()
    {
        isDrawing = true;
        gesturePoints.Clear();
        startPos = transform.position;
        if (magicTrail != null)
        {
            magicTrail.enabled = true;
            magicTrail.Clear();
        }
    }

    void EndGesture()
    {
        isDrawing = false;
        if (magicTrail != null)
            magicTrail.enabled = false;

        string recognizedSpell = RecognizeGesture(gesturePoints);
        if (!string.IsNullOrEmpty(recognizedSpell))
        {
            CastSpell(recognizedSpell);
        }
    }

    void CastSpell(string spellName)
    {
        var spell = System.Array.Find(spells, s => s.spellName.ToLower() == spellName.ToLower());
        if (spell != null && spell.spellPrefab != null)
        {
            GameObject go = Instantiate(spell.spellPrefab, transform.position, transform.rotation);
            if (go.TryGetComponent<Rigidbody>(out var rb))
            {
                rb.AddForce(transform.forward * 15f, ForceMode.VelocityChange);
            }

            if (castEffect != null)
                castEffect.Play();

            // Хаптик
            controller.SendHapticImpulse(0.7f, 0.2f);

            OnSpellCast?.Invoke(spellName);
            Debug.Log($"Заклинание: {spellName}!");
        }
    }

    string RecognizeGesture(List<Vector3> points)
    {
        if (points.Count < 15) return null; // Исправлено: Count вместо Length

        Vector2[] normalized = NormalizeGesture(points);
        if (IsCircle(normalized)) return "щит";
        if (IsLineDown(normalized)) return "огонь";
        if (IsZigzag(normalized)) return "молния";

        return null;
    }

    Vector2[] NormalizeGesture(List<Vector3> points)
    {
        Vector2[] result = new Vector2[points.Count];
        for (int i = 0; i < points.Count; i++)
        {
            result[i] = new Vector2(points[i].x - startPos.x, points[i].y - startPos.y);
        }
        return result;
    }

    bool IsCircle(Vector2[] p)
    {
        float sum = 0;
        for (int i = 0; i < p.Length; i++)
        {
            Vector2 a = p[i];
            Vector2 b = p[(i + 1) % p.Length];
            sum += (b.x - a.x) * (b.y + a.y);
        }
        return Mathf.Abs(sum) > 0.8f;
    }

    bool IsLineDown(Vector2[] p)
    {
        float avgY = 0;
        foreach (var v in p) avgY += v.y;
        avgY /= p.Length; // Исправлено: p.Length
        return avgY < -0.15f;
    }
    bool IsZigzag(Vector2[] p)
    {
        int changes = 0;
        Vector2 prev = p[1] - p[0];
        for (int i = 2; i < p.Length; i++)
        {
            Vector2 curr = p[i] - p[i - 1];
            if (Vector2.Dot(prev.normalized, curr.normalized) < -0.3f)
                changes++;
            prev = curr;
        }
        return changes >= 2;
    }

    // Для голоса
    public void TryCastByVoice(string keyword)
    {
        string spell = keyword.ToLower() switch
        {
            "огонь" or "fire" => "огонь",
            "вода" or "water" => "вода",
            "лед" or "ice" => "лед",
            "щит" or "shield" => "щит",
            _ => null
        };
        if (spell != null) CastSpell(spell);
    }
}