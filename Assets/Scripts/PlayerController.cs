using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// The white square: WASD to move, mouse to aim, hold left click to shoot.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 6f;
    [SerializeField] private Bullet bulletPrefab;
    [SerializeField] private float fireInterval = 0.18f;
    [SerializeField] private float bulletSpeed = 14f;
    [SerializeField] private int maxHealth = 3;
    [SerializeField] private float invulnerableTime = 1f;
    [SerializeField] private AudioClip shotClip;
    [SerializeField, Range(0f, 1f)] private float shotVolume = 0.35f;

    public event System.Action<int> HealthChanged;
    public event System.Action Died;

    public int Health { get; private set; }
    public bool IsAlive => Health > 0;

    private Rigidbody2D body;
    private SpriteRenderer sprite;
    private Camera cam;
    private Vector2 moveInput;
    private float nextShotTime;
    private float invulnerableUntil;

    public void Configure(Bullet bullet, AudioClip shot)
    {
        bulletPrefab = bullet;
        shotClip = shot;
    }

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        sprite = GetComponent<SpriteRenderer>();
        cam = Camera.main;
        Health = maxHealth;
    }

    private void Update()
    {
        if (!IsAlive || Time.timeScale == 0f) return; // dead or paused

        Keyboard keyboard = Keyboard.current;
        moveInput = Vector2.zero;
        if (keyboard != null)
        {
            if (keyboard.wKey.isPressed) moveInput.y += 1f;
            if (keyboard.sKey.isPressed) moveInput.y -= 1f;
            if (keyboard.aKey.isPressed) moveInput.x -= 1f;
            if (keyboard.dKey.isPressed) moveInput.x += 1f;
        }
        moveInput = Vector2.ClampMagnitude(moveInput, 1f);

        Mouse mouse = Mouse.current;
        if (mouse == null || cam == null) return;

        Vector2 aim = (Vector2)cam.ScreenToWorldPoint(mouse.position.ReadValue()) - (Vector2)transform.position;
        if (aim.sqrMagnitude > 0.0001f)
        {
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg);
        }

        if (mouse.leftButton.isPressed && Time.time >= nextShotTime && aim.sqrMagnitude > 0.0001f)
        {
            nextShotTime = Time.time + fireInterval;
            Fire(aim.normalized);
        }
    }

    private void FixedUpdate()
    {
        if (!IsAlive) return;
        Vector2 next = body.position + moveInput * moveSpeed * Time.fixedDeltaTime;
        body.MovePosition(ClampToView(next));
    }

    private void Fire(Vector2 direction)
    {
        if (bulletPrefab == null) return;
        Bullet bullet = Instantiate(bulletPrefab, (Vector2)transform.position + direction * 0.45f, Quaternion.identity);
        bullet.Launch(direction * bulletSpeed);
        UIAudio.PlaySfx(shotClip, shotVolume, Random.Range(0.9f, 1.1f));
    }

    public void TakeHit()
    {
        if (!IsAlive || Time.time < invulnerableUntil) return;

        Health--;
        invulnerableUntil = Time.time + invulnerableTime;
        HealthChanged?.Invoke(Health);

        if (GameSettings.ScreenShake && cam != null)
        {
            cam.transform.DOKill(true);
            cam.transform.DOShakePosition(0.25f, 0.3f, 20);
        }

        sprite.DOKill(true);
        if (IsAlive)
        {
            // Blink while invulnerable
            sprite.DOFade(0.2f, 0.1f).SetLoops(10, LoopType.Yoyo);
        }
        else
        {
            sprite.DOFade(0f, 0.4f);
            Died?.Invoke();
        }
    }

    private Vector2 ClampToView(Vector2 position)
    {
        if (cam == null) return position;
        float halfHeight = cam.orthographicSize - 0.4f;
        float halfWidth = cam.orthographicSize * cam.aspect - 0.4f;
        Vector2 centre = cam.transform.position;
        return new Vector2(
            Mathf.Clamp(position.x, centre.x - halfWidth, centre.x + halfWidth),
            Mathf.Clamp(position.y, centre.y - halfHeight, centre.y + halfHeight));
    }

    private void OnDestroy()
    {
        if (sprite != null) sprite.DOKill();
    }
}
