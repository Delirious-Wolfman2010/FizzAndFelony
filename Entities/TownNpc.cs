using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using YourProjectName.Core;
using YourProjectName.Systems;

namespace YourProjectName.Entities;

public class TownNpc
{
    public Vector3 Position;
    public bool IsFed { get; }
    public ResidentProfile Profile { get; }
    public Texture2D Sheet { get; }
    public DrinkEffect ActiveEffect { get; private set; } = DrinkEffect.None;

    private Vector3 _moveDir;
    private float _changeDirTimer;
    private float _effectTimer;
    private float _animTimer;
    private int _currentFrame;

    public TownNpc(Vector3 startPos, bool isFed, Texture2D sheet, Random rng, ResidentProfile profile = null)
    {
        Position = startPos;
        IsFed = isFed;
        Sheet = sheet;
        Profile = profile;
        PickNewDirection(rng);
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
        _effectTimer = 8f;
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

        if (ActiveEffect == DrinkEffect.SuperSpeed)
            speed = 8.5f;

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

        if (ActiveEffect == DrinkEffect.Levitate)
        {
            Position.Y = MathHelper.Lerp(Position.Y, 2.3f + MathF.Sin((float)gameTime.TotalGameTime.TotalSeconds * 5f + Position.X) * 0.25f, 4f * dt);
        }
        else
        {
            Position.Y = MathHelper.Lerp(Position.Y, 0f, 6f * dt);
        }

        _animTimer += dt * (speed / 2.2f);
        if (_animTimer >= 0.16f)
        {
            _animTimer = 0f;
            _currentFrame = (_currentFrame + 1) % 4;
        }
    }

    public void Draw(Renderer3D renderer, Camera3D camera, GameTime gameTime)
    {
        if (Vector3.DistanceSquared(Position, camera.Position) > 1600f)
            return;

        Color statusTint = Color.White;

        if (!IsFed)
        {
            if (ActiveEffect == DrinkEffect.RadioactiveGlow)
            {
                float pulse = (MathF.Sin((float)gameTime.TotalGameTime.TotalSeconds * 12f) + 1f) * 0.5f;
                statusTint = Color.Lerp(Color.LimeGreen, Color.White, pulse);
            }
            else if (ActiveEffect == DrinkEffect.SuperSpeed)
            {
                statusTint = Color.OrangeRed;
            }
            else if (ActiveEffect == DrinkEffect.Levitate)
            {
                statusTint = Color.Cyan;
            }
        }

        float screenRightDot = Vector3.Dot(_moveDir, camera.RightXZ);
        bool flipLeft = screenRightDot < 0f;

        Rectangle frameRect = new(_currentFrame * 64, 0, 64, 96);
        renderer.DrawBillboard(Sheet, Position, new Vector2(1.0f, 1.5f), statusTint, camera, frameRect, flipLeft);
    }
}
