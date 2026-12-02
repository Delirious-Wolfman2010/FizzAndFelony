using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using FizzAndFelony.Core;
using FizzAndFelony.Systems;

namespace FizzAndFelony.Entities;

public class Player
{
    public Vector3 Position;
    public float WalkSpeed { get; set; } = 5.5f;
    public float SprintSpeed { get; set; } = 9.0f;
    public float FacingYaw { get; private set; } = 0f;

    public float VerticalVelocity { get; private set; }
    public bool IsGrounded => Position.Y <= 0.001f;

    private const float JumpSpeed = 7.4f;
    private const float Gravity = 20.5f;
    private float _walkCycle;

    public Player(Vector3 startPos)
    {
        Position = startPos;
    }

    public void Update(GameTime gameTime, Camera3D camera, bool lockMovement, bool insideWarehouse)
    {
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        Vector3 move = Vector3.Zero;
        bool isSprinting = false;

        if (!lockMovement)
        {
            Vector3 forward = camera.ForwardXZ;
            Vector3 right = camera.RightXZ;

            if (KeybindManager.IsActionDown(GameAction.MoveForward)) move += forward;
            if (KeybindManager.IsActionDown(GameAction.MoveBackward)) move -= forward;
            if (KeybindManager.IsActionDown(GameAction.MoveRight)) move += right;
            if (KeybindManager.IsActionDown(GameAction.MoveLeft)) move -= right;

            Vector2 stick = InputManager.LeftStick;
            if (stick != Vector2.Zero)
                move += forward * stick.Y + right * stick.X;

            isSprinting = KeybindManager.IsActionDown(GameAction.Sprint) || InputManager.IsKeyDown(Keys.RightShift);

            if ((InputManager.IsKeyPressed(Keys.Space) || InputManager.IsButtonPressed(Buttons.A)) && IsGrounded)
            {
                VerticalVelocity = JumpSpeed;
            }
        }

        if (!IsGrounded || VerticalVelocity > 0f)
        {
            VerticalVelocity -= Gravity * dt;
            Position.Y += VerticalVelocity * dt;
            if (Position.Y <= 0f)
            {
                Position.Y = 0f;
                VerticalVelocity = 0f;
            }
        }

        if (move != Vector3.Zero)
        {
            float inputMagnitude = Math.Clamp(move.Length(), 0f, 1f);
            move.Normalize();

            float targetYaw = MathF.Atan2(-move.X, -move.Z);
            FacingYaw = LerpAngle(FacingYaw, targetYaw, MathHelper.Clamp(14f * dt, 0f, 1f));

            float currentSpeed = (isSprinting ? SprintSpeed : WalkSpeed) * inputMagnitude;
            Vector3 velocity = move * currentSpeed * dt;

            Vector3 nextX = Position + new Vector3(velocity.X, 0f, 0f);
            if (!TownMap.CollidesWithWall(nextX, 0.45f, insideWarehouse))
                Position.X = nextX.X;

            Vector3 nextZ = Position + new Vector3(0f, 0f, velocity.Z);
            if (!TownMap.CollidesWithWall(nextZ, 0.45f, insideWarehouse))
                Position.Z = nextZ.Z;

            if (IsGrounded)
            {
                float cycleSpeed = (isSprinting ? 16f : 11f) * Math.Max(0.45f, inputMagnitude);
                _walkCycle += dt * cycleSpeed;
            }
        }
        else if (IsGrounded)
        {
            _walkCycle = MathHelper.Lerp(_walkCycle, 0f, MathHelper.Clamp(10f * dt, 0f, 1f));
        }
    }

    private static float LerpAngle(float from, float to, float t)
    {
        float diff = MathHelper.WrapAngle(to - from);
        return from + diff * t;
    }

    public void Draw(Renderer3D renderer, CustomSoda equippedCan, Camera3D camera)
    {
        if (camera.IsFirstPerson)
        {
            if (equippedCan != null)
                renderer.DrawFirstPersonCan3D(camera, equippedCan.CanColor, _walkCycle);
            return;
        }

        renderer.DrawCharacter3D(
            Position,
            FacingYaw,
            _walkCycle,
            coatColor: new Color(45, 75, 135),
            hairColor: new Color(45, 32, 22),
            isFed: false,
            wearHat: true
        );

        if (equippedCan != null)
        {
            Vector3 handLocal = new(0.36f, 0.90f, -0.24f);
            Vector3 handWorld = Position + Vector3.Transform(handLocal, Matrix.CreateRotationY(FacingYaw));
            renderer.DrawCan3D(handWorld, FacingYaw, equippedCan.CanColor, scale: 1.05f);
        }
    }
}
