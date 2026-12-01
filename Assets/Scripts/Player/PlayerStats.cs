using UnityEngine;

// Only job: hold the player's lives, fireball ammo, invincibility and damage cooldown.
// Powerups write into this; PlayerController and enemies read from it.
public class PlayerStats
{
    private const float HurtCooldown = 1.5f; // after a hit, no further damage for this long

    public int Lives { get; private set; }
    public int FireballCharges { get; private set; }
    public float InvincibleTimeLeft { get; private set; }
    public float HurtCooldownLeft { get; private set; }

    public bool IsInvincible => InvincibleTimeLeft > 0f;
    public bool IsRecovering => HurtCooldownLeft > 0f;
    public bool IsDead => Lives <= 0;

    public PlayerStats(int startingLives)
    {
        Lives = startingLives;
    }

    public void Tick(float deltaTime)
    {
        InvincibleTimeLeft = Mathf.Max(0f, InvincibleTimeLeft - deltaTime);
        HurtCooldownLeft = Mathf.Max(0f, HurtCooldownLeft - deltaTime);
    }

    public void AddLife() => Lives++;

    public void AddFireballs(int amount) => FireballCharges += amount;

    public bool TryUseFireball()
    {
        if (FireballCharges <= 0) return false;
        FireballCharges--;
        return true;
    }

    public void GrantInvincibility(float seconds)
    {
        InvincibleTimeLeft = Mathf.Max(InvincibleTimeLeft, seconds);
    }

    // Enemies call this. Ignored while invincible, while recovering from a recent hit, or when already dead.
    public void TakeDamage()
    {
        if (IsInvincible || IsRecovering || IsDead) return;

        Lives = Mathf.Max(0, Lives - 1);
        HurtCooldownLeft = HurtCooldown;
    }
}