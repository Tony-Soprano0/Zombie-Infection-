using System.Collections;
using UnityEngine;



/// <summary>
/// Starts a boss fight when the hero walks into the arena: gates close, the screen darkens,
/// a heavy sound plays, the boss is introduced by name, then the fight starts.
/// When the boss is taken down the gates open again.
/// </summary>
public class BossArena : MonoBehaviour
{
    Survivor boss;
    BossGate leftGate, rightGate;
    SpriteRenderer bossDoor;
    LevelArt art;
    bool started;

    public void Setup(Survivor b, BossGate left, BossGate right, LevelArt doorArt)
    {
        boss = b;
        leftGate = left;
        rightGate = right;
        art = doorArt;
        boss.SetDormant(true);

        // Adam Smasher waits behind a big door at the back of the arena.
        if (art != null && art.bossDoorClosed != null)
        {
            GameObject d = new GameObject("BossDoor");
            d.transform.SetParent(transform, false);
            d.transform.position = boss.transform.position;
            bossDoor = d.AddComponent<SpriteRenderer>();
            bossDoor.sprite = art.bossDoorClosed;
            bossDoor.sortingOrder = -3;
            float s = 4.6f / bossDoor.sprite.bounds.size.y;
            d.transform.localScale = new Vector3(s * 1.1f, s, 1f);
            d.transform.position += new Vector3(0, bossDoor.sprite.bounds.size.y * s / 2f, 0);
            boss.SetVisible(false);
        }
    }

    void Update()
    {
        if (started || boss == null) return;
        GameManager gm = GameManager.Instance;
        if (gm == null || !gm.IsPlaying || gm.Hero == null) return;

        float enterX = leftGate != null ? leftGate.transform.position.x + 2.5f : boss.transform.position.x - 12f;
        if (gm.Hero.transform.position.x > enterX)
        {
            started = true;
            StartCoroutine(Entrance(gm));
        }
    }

    IEnumerator Entrance(GameManager gm)
    {
        gm.BeginBossIntro(boss);
        if (leftGate != null && rightGate != null)
            CameraFollow.LockX((leftGate.transform.position.x + rightGate.transform.position.x) / 2f);
        if (leftGate != null) leftGate.SetClosed(true);
        if (rightGate != null) rightGate.SetClosed(true);
        AudioManager.Play(Sfx.GateClose);
        AudioManager.PlayMusic(AudioManager.Track.None);
        yield return new WaitForSeconds(0.7f);

        if (bossDoor != null)
        {
            bossDoor.sprite = art.bossDoorOpen;            // doors open...
            AudioManager.Play(Sfx.Door);
            yield return new WaitForSeconds(0.5f);
        }
        boss.SetVisible(true);                            // ...and he steps out
        AudioManager.Play(Sfx.BossEntrance);
        CameraFollow.Shake(0.5f, 0.6f);
        Fx.Burst(boss.transform.position + Vector3.up, new Color(1f, 0.4f, 0.2f), 24, 7f);
        yield return new WaitForSeconds(1.6f);

        AudioManager.PlayMusic(AudioManager.Track.Boss);
        boss.SetDormant(false);
        gm.EndBossIntro(boss);

        // Wait until the boss is down, then open the gates.
        while (boss != null && !boss.IsInfected) yield return null;
        yield return new WaitForSeconds(0.8f);
        if (leftGate != null) leftGate.SetClosed(false);
        if (rightGate != null) rightGate.SetClosed(false);
        CameraFollow.LockX(null);
        AudioManager.Play(Sfx.Door);
        AudioManager.PlayMusic(AudioManager.Track.Level);
    }
}
