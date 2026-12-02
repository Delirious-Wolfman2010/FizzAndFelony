using System;
using Microsoft.Xna.Framework;
using FizzAndFelony.Core;
using FizzAndFelony.Systems;

namespace FizzAndFelony.Entities;

public class TownNpc
{
    public Vector3 Position;
    public bool IsFed { get; }
    public ResidentProfile Profile { get; }
    public DrinkEffect ActiveEffect { get; private set; } = DrinkEffect.None;

    private Vector3 _moveDir;
    private float _facingYaw;
    private float _changeDirTimer;
    private float _effectTimer;
    private float _walkCycle;
    private float _visualScale = 1f;

    public TownNpc(Vector3 startPos, bool isFed, Random rng, ResidentProfile profile = null)
    {
        Position = startPos;
        IsFed = isFed;
        Profile = profile;
        PickNewDirection(rng);
        _facingYaw = MathF.Atan2(-_moveDir.X, -_moveDir.Z);
    }

    private void PickNewDirection(Random rng)
    {
        float angle = (float)(rng.NextDouble() * MathHelper.TwoPi);
        _moveDir = new Vector3(MathF.Cos(angle), 0f, MathF.Sin(angle));
        _changeDirTimer = 1.5f + (float)rng.NextDouble() * 3.0f;
    }

    public void DrinkSoda(CustomSoda soda)
    {
        ActiveEffect = soda.SideEffect;
        _effectTimer = 10f;
    }

    public void Update(GameTime gameTime, Vector3 playerPos, bool canSeePlayer, Random rng, out bool bustedPlayer)
    {
        bustedPlayer = false;
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;

        if (_effectTimer > 0f)
        {
            _effectTimer -= dt;
            if (_effectTimer <= 0f)
            {
                ActiveEffect = DrinkEffect.None;
                Position.Y = 0f;
            }
        }

        float speed = IsFed ? 2.6f : 1.75f;
        if (ActiveEffect == DrinkEffect.SuperSpeed) speed = 8.5f;
        else if (ActiveEffect == DrinkEffect.TinyShrink) speed = 3.6f;

        if (IsFed && canSeePlayer && Vector3.Distance(Position, playerPos) < 11f)
        {
            Vector3 toPlayer = playerPos - Position;
            toPlayer.Y = 0f;
            if (toPlayer.Length() < 1.1f)
            {
                bustedPlayer = true;
                return;
            }
            toPlayer.Normalize();
            _moveDir = toPlayer;
            speed = 4.6f;
        }
        else
        {
            _changeDirTimer -= dt;
            if (_changeDirTimer <= 0f)
                PickNewDirection(rng);
        }

        Vector3 step = _moveDir * speed * dt;
        if (!TownMap.CollidesWithWall(Position + new Vector3(step.X, 0f, 0f), 0.4f, insideWarehouse: false))
            Position.X += step.X;
        else
            _moveDir.X = -_moveDir.X;

        if (!TownMap.CollidesWithWall(Position + new Vector3(0f, 0f, step.Z), 0.4f, insideWarehouse: false))
            Position.Z += step.Z;
        else
            _moveDir.Z = -_moveDir.Z;

        float targetYaw = MathF.Atan2(-_moveDir.X, -_moveDir.Z);
        float diff = MathHelper.WrapAngle(targetYaw - _facingYaw);
        _facingYaw += diff * MathHelper.Clamp(10f * dt, 0f, 1f);

        if (ActiveEffect == DrinkEffect.Levitate)
            Position.Y = MathHelper.Lerp(Position.Y, 2.3f + MathF.Sin((float)gameTime.TotalGameTime.TotalSeconds * 5f + Position.X) * 0.25f, 4f * dt);
        else
            Position.Y = MathHelper.Lerp(Position.Y, 0f, 6f * dt);

        float targetScale = ActiveEffect switch
        {
            DrinkEffect.MegaSize => 1.65f,
            DrinkEffect.TinyShrink => 0.52f,
            _ => 1.0f
        };
        _visualScale = MathHelper.Lerp(_visualScale, targetScale, 5f * dt);

        _walkCycle += dt * speed * 4.5f;
    }

    public void Draw(Renderer3D renderer, Camera3D camera, GameTime gameTime)
    {
        if (Vector3.DistanceSquared(Position, camera.Position) > 1600f)
            return;

        Color? statusTint = null;
        float t = (float)gameTime.TotalGameTime.TotalSeconds;

        if (!IsFed)
        {
            if (ActiveEffect == DrinkEffect.RadioactiveGlow)
            {
                float pulse = (MathF.Sin(t * 12f) + 1f) * 0.5f;
                statusTint = Color.Lerp(Color.LimeGreen, Color.White, pulse);
            }
            else if (ActiveEffect == DrinkEffect.SuperSpeed)
                statusTint = Color.OrangeRed;
            else if (ActiveEffect == DrinkEffect.Levitate)
                statusTint = Color.Cyan;
            else if (ActiveEffect == DrinkEffect.DiscoRainbow)
            {
                byte r = (byte)((MathF.Sin(t * 9f) + 1f) * 127f);
                byte g = (byte)((MathF.Sin(t * 9f + 2.09f) + 1f) * 127f);
                byte b = (byte)((MathF.Sin(t * 9f + 4.18f) + 1f) * 127f);
                statusTint = new Color(r, g, b);
            }
        }

        Color coat = Profile?.CoatColor ?? new Color(26, 30, 38);
        Color hair = Profile?.HairColor ?? new Color(20, 20, 24);

        renderer.DrawCharacter3D(
            Position,
            _facingYaw,
            _walkCycle,
            coat,
            hair,
            IsFed,
            wearHat: false,
            isFemale: Profile?.IsFemale ?? false,
            tintOverride: statusTint,
            scale: _visualScale
        );
    }
}
