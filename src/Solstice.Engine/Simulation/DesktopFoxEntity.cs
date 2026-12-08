using SkiaSharp;
using Solstice.Core.Models;

namespace Solstice.Engine.Simulation;

public enum FoxBehaviorState
{
    Walking,
    Sitting,
    Sleeping,
    Stretching,
    LookingAround,
    FollowingMouse,
    HappyPetted,
    InspectingSnowman
}

/// <summary>
/// Ember — an original, charming animated desktop fox that lives along the taskbar,
/// reacts to mouse movement, can be petted, follows the cursor, and interacts with snowmen.
/// </summary>
public sealed class DesktopFoxEntity
{
    public float X { get; set; } = 260f;
    public float Y { get; set; } = 900f;
    public bool FacingRight { get; private set; } = true;
    public FoxBehaviorState State { get; private set; } = FoxBehaviorState.Walking;
    public float AnimTime { get; private set; }
    public float TailWagPhase { get; private set; }
    public float BlinkTimer { get; private set; } = 3.2f;
    public bool IsBlinking { get; private set; }
    public float PetCooldown { get; private set; }

    private float _stateTimer = 4f;
    private float _targetX = 520f;
    private float _zzzTimer;

    public event Action? Petted;

    public SKRect GetHitBox(float scale)
    {
        float w = 72f * scale;
        float h = 56f * scale;
        return new SKRect(X - w * 0.5f, Y - h, X + w * 0.5f, Y + 6f);
    }

    public bool HitTest(float px, float py, float scale) => GetHitBox(scale).Contains(px, py);

    public void OnPet(ParticlePool pool, float scale)
    {
        if (PetCooldown > 0f) return;
        PetCooldown = 0.45f;
        State = FoxBehaviorState.HappyPetted;
        _stateTimer = 2.0f;

        for (int i = 0; i < 3; i++)
            pool.SpawnHeart(X + (Random.Shared.NextSingle() - 0.5f) * 32f * scale, Y - 42f * scale);

        Petted?.Invoke();
    }

    public void Update(
        float dt,
        float monitorWidth,
        float groundY,
        FoxConfig config,
        float mouseX,
        float mouseY,
        IReadOnlyList<SnowmanState> snowmen,
        ParticlePool pool)
    {
        if (!config.Visible) return;

        Y = groundY;
        X = Math.Clamp(X, 48f, Math.Max(100f, monitorWidth - 48f));

        AnimTime += dt;
        TailWagPhase += dt * (State == FoxBehaviorState.HappyPetted ? 14f : 4.5f);
        if (PetCooldown > 0f) PetCooldown = MathF.Max(0f, PetCooldown - dt);

        BlinkTimer -= dt;
        if (BlinkTimer <= 0f)
        {
            IsBlinking = !IsBlinking;
            BlinkTimer = IsBlinking ? 0.14f : 2.5f + Random.Shared.NextSingle() * 3.5f;
        }

        _stateTimer -= dt;

        // Check if mouse is nearby and fox should follow occasionally
        float mouseDistX = mouseX - X;
        float mouseDistY = MathF.Abs(mouseY - Y);
        if (config.FollowMouse && State != FoxBehaviorState.HappyPetted && State != FoxBehaviorState.Sleeping)
        {
            if (mouseDistY < 160f && MathF.Abs(mouseDistX) > 70f && MathF.Abs(mouseDistX) < 340f && Random.Shared.NextSingle() < dt * 0.35f)
            {
                State = FoxBehaviorState.FollowingMouse;
                _stateTimer = 3.2f;
            }
        }

        float moveSpeed = 68f * Math.Clamp(config.WalkSpeed, 0.4f, 2.2f);

        switch (State)
        {
            case FoxBehaviorState.Walking:
                MoveToward(_targetX, moveSpeed * dt);
                if (MathF.Abs(_targetX - X) < 10f || _stateTimer <= 0f)
                    PickNextBehavior(monitorWidth, snowmen);
                break;

            case FoxBehaviorState.FollowingMouse:
                MoveToward(Math.Clamp(mouseX, 55f, monitorWidth - 55f), moveSpeed * 1.25f * dt);
                if (MathF.Abs(mouseX - X) < 55f || _stateTimer <= 0f)
                {
                    State = FoxBehaviorState.Sitting;
                    _stateTimer = 2.5f;
                }
                break;

            case FoxBehaviorState.InspectingSnowman:
                MoveToward(_targetX, moveSpeed * 0.9f * dt);
                if (MathF.Abs(_targetX - X) < 16f)
                {
                    if (_stateTimer <= 0f)
                        PickNextBehavior(monitorWidth, snowmen);
                }
                break;

            case FoxBehaviorState.Sleeping:
                _zzzTimer -= dt;
                if (_zzzTimer <= 0f)
                {
                    _zzzTimer = 1.4f;
                    pool.SpawnZzz(X + (FacingRight ? 18f : -18f), Y - 34f * config.Scale);
                }
                if (_stateTimer <= 0f)
                {
                    State = FoxBehaviorState.Stretching;
                    _stateTimer = 1.8f;
                }
                break;

            case FoxBehaviorState.Sitting:
            case FoxBehaviorState.Stretching:
            case FoxBehaviorState.LookingAround:
            case FoxBehaviorState.HappyPetted:
                if (State == FoxBehaviorState.LookingAround && MathF.Abs(mouseDistX) < 280f)
                    FacingRight = mouseDistX >= 0f;
                if (_stateTimer <= 0f)
                    PickNextBehavior(monitorWidth, snowmen);
                break;
        }
    }

    private void MoveToward(float targetX, float maxStep)
    {
        float dx = targetX - X;
        if (MathF.Abs(dx) > 1f)
            FacingRight = dx > 0f;
        float step = Math.Clamp(dx, -maxStep, maxStep);
        X += step;
    }

    private void PickNextBehavior(float monitorWidth, IReadOnlyList<SnowmanState> snowmen)
    {
        float roll = Random.Shared.NextSingle();
        if (snowmen.Count > 0 && roll < 0.2f)
        {
            var sm = snowmen[Random.Shared.Next(snowmen.Count)];
            float smX = sm.XRatio * monitorWidth;
            _targetX = smX + (smX > X ? -62f : 62f);
            _targetX = Math.Clamp(_targetX, 55f, Math.Max(100f, monitorWidth - 55f));
            State = FoxBehaviorState.InspectingSnowman;
            _stateTimer = 5.5f;
        }
        else if (roll < 0.56f)
        {
            _targetX = 65f + Random.Shared.NextSingle() * Math.Max(100f, monitorWidth - 130f);
            State = FoxBehaviorState.Walking;
            _stateTimer = 6f + Random.Shared.NextSingle() * 5f;
        }
        else if (roll < 0.72f)
        {
            State = FoxBehaviorState.Sitting;
            _stateTimer = 3f + Random.Shared.NextSingle() * 3.5f;
        }
        else if (roll < 0.84f)
        {
            State = FoxBehaviorState.LookingAround;
            _stateTimer = 2.8f + Random.Shared.NextSingle() * 2.2f;
        }
        else if (roll < 0.93f)
        {
            State = FoxBehaviorState.Sleeping;
            _stateTimer = 7f + Random.Shared.NextSingle() * 5f;
        }
        else
        {
            State = FoxBehaviorState.Stretching;
            _stateTimer = 1.9f;
        }
    }
}
