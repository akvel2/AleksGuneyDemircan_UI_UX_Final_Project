using DG.Tweening;
using UnityEngine;

/// <summary>
/// A white triangle that hunts the player and hurts them on contact.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class Enemy : MonoBehaviour
{
    [SerializeField] private float speed = 2.5f;
    [SerializeField] private int health = 1;
    [SerializeField] private int scoreValue = 10;

    public event System.Action<Enemy> Killed;

    public int ScoreValue => scoreValue;
    public bool IsDead { get; private set; }

    private Rigidbody2D body;
    private PlayerController target;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
    }

    public void Init(PlayerController player, float moveSpeed)
    {
        target = player;
        speed = moveSpeed;
        transform.localScale = Vector3.zero;
        transform.DOScale(1f, 0.25f).SetEase(Ease.OutBack);
    }

    private void FixedUpdate()
    {
        if (IsDead || target == null || !target.IsAlive)
        {
            body.linearVelocity = Vector2.zero;
            return;
        }

        Vector2 toPlayer = (Vector2)target.transform.position - body.position;
        Vector2 direction = toPlayer.normalized;
        body.linearVelocity = direction * speed;
        // The triangle sprite points up, so turn its tip towards the player.
        body.MoveRotation(Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f);
    }

    public void Hit()
    {
        if (IsDead) return;
        health--;
        if (health <= 0)
        {
            Die();
        }
        else
        {
            transform.DOKill(true);
            transform.DOPunchScale(Vector3.one * 0.3f, 0.15f);
        }
    }

    private void Die()
    {
        IsDead = true;
        Killed?.Invoke(this);
        GetComponent<Collider2D>().enabled = false;
        body.linearVelocity = Vector2.zero;
        transform.DOKill();
        transform.DOScale(0f, 0.15f).SetEase(Ease.InBack).OnComplete(() => Destroy(gameObject));
    }

    private void OnTriggerEnter2D(Collider2D other) => TryHurt(other);

    private void OnTriggerStay2D(Collider2D other) => TryHurt(other);

    private void TryHurt(Collider2D other)
    {
        if (IsDead) return;
        PlayerController player = other.GetComponent<PlayerController>();
        if (player != null) player.TakeHit();
    }

    private void OnDestroy()
    {
        transform.DOKill();
    }
}
