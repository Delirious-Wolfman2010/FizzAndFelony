using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using YourProjectName.Core;
using YourProjectName.Systems;

namespace YourProjectName.Entities;

public class Player
{
    public Vector3 Position;
    public float WalkSpeed { get; set; } = 5.5f;
    public float SprintSpeed { get; set; } = 9.0f;
    public Vector2 Size { get; } = new(1.0f, 1.5f);

    private float _animTimer;
    private int _currentFrame;
    private bool _facingLeft;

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

            if (InputManager.IsKeyDown(Keys.W)) move += forward;
            if (InputManager.IsKeyDown(Keys.S)) move -= forward;
            if (InputManager.IsKeyDown(Keys.D))
            {
                move += right;
                _facingLeft = false;
            }
            if (InputManager.IsKeyDown(Keys.A))
            {
                move -= right;
                _facingLeft = true;
            }

            isSprinting = InputManager.IsKeyDown(Keys.LeftShift) || InputManager.IsKeyDown(Keys.RightShift);
        }

        if (move != Vector3.Zero)
        {
            move.Normalize();
            float currentSpeed = isSprinting ? SprintSpeed : WalkSpeed;
            Vector3 velocity = move * currentSpeed * dt;

            Vector3 nextX = Position + new Vector3(velocity.X, 0f, 0f);
            if (!TownMap.CollidesWithWall(nextX, 0.45f, insideWarehouse))
                Position.X = nextX.X;

            Vector3 nextZ = Position + new Vector3(0f, 0f, velocity.Z);
            if (!TownMap.CollidesWithWall(nextZ, 0.45f, insideWarehouse))
                Position.Z = nextZ.Z;

            float frameDuration = isSprinting ? 0.08f : 0.13f;
            _animTimer += dt;
            if (_animTimer >= frameDuration)
            {
                _animTimer = 0f;
                _currentFrame = (_currentFrame + 1) % 4;
            }
        }
        else
        {
            _currentFrame = 0;
            _animTimer = 0f;
        }
    }

    public void Draw(Renderer3D renderer, Texture2D spriteSheet, Camera3D camera)
    {
        Rectangle frameRect = new(_currentFrame * 64, 0, 64, 96);
        renderer.DrawBillboard(spriteSheet, Position, Size, Color.White, camera, frameRect, _facingLeft);
    }
}
