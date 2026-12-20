using UnityEngine;

/// <summary>
/// Keycard dropped by the guard marked "Y". It pops up, then flies to the Subject (so it can never be
/// lost in a pit or forgotten before a checkpoint). Opens security doors.
/// </summary>
public class Keycard : MonoBehaviour
{
    float age;
    bool collected;

    void Update()
    {
        age += Time.deltaTime;
        transform.localScale = new Vector3(Mathf.Cos(Time.time * 4f), 1f, 1f) * 0.7f;   // spinning card

        GameManager gm = GameManager.Instance;
        if (gm == null || gm.Hero == null) return;
        if (age < 0.5f) { transform.position += Vector3.up * Time.deltaTime * 1.5f; return; }

        Vector3 target = gm.Hero.transform.position + Vector3.up * 0.6f;
        transform.position = Vector3.MoveTowards(transform.position, target, Time.deltaTime * (6f + age * 6f));
        if (!collected && Vector3.Distance(transform.position, target) < 0.3f) Collect(gm);
    }

    void Collect(GameManager gm)
    {
        collected = true;
        gm.SetKeycard(true);
        AudioManager.Play(Sfx.Keycard);
        ScoreEvents.RaiseMessage("KEYCARD ACQUIRED - open the security door");
        Destroy(gameObject);
    }
}
