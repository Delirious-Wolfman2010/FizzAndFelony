using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using YourProjectName.Systems;

namespace YourProjectName.Core;

public class Camera3D
{
    public Vector3 Position { get; private set; }
    public Vector3 Target { get; private set; }
    public Matrix View { get; private set; }
    public Matrix Projection { get; private set; }

    public float Yaw { get; private set; } = 0f;
    public float Pitch { get; private set; } = DefaultPitch;

    private const float BaseDistance = 8.8f;
    private const float YawSpeed = 2.2f;
    private const float PitchSpeed = 1.6f;
    private const float PitchReturnSpeed = 5.0f;

    private static readonly float DefaultPitch = MathHelper.ToRadians(35f);
    private static readonly float MinPitch = MathHelper.ToRadians(15f);
    private static readonly float MaxPitch = MathHelper.ToRadians(65f);

    private float _currentDistance = BaseDistance;

    public Vector3 ForwardXZ => new(-MathF.Sin(Yaw), 0f, -MathF.Cos(Yaw));
    public Vector3 RightXZ => new(MathF.Cos(Yaw), 0f, -MathF.Sin(Yaw));

    public Camera3D(float aspectRatio)
    {
        Projection = Matrix.CreatePerspectiveFieldOfView(
            MathHelper.ToRadians(45f),
            aspectRatio,
            0.1f,
            120f
        );
        Update(Vector3.Zero, 1f, insideWarehouse: true, lockInput: true);
    }

    public void Update(Vector3 targetPosition, float dt, bool insideWarehouse, bool lockInput = false)
    {
        bool tilting = false;

        if (!lockInput)
        {
            if (InputManager.IsKeyDown(Keys.Left)) Yaw += YawSpeed * dt;
            if (InputManager.IsKeyDown(Keys.Right)) Yaw -= YawSpeed * dt;

            if (InputManager.IsKeyDown(Keys.Up))
            {
                Pitch += PitchSpeed * dt;
                tilting = true;
            }
            if (InputManager.IsKeyDown(Keys.Down))
            {
                Pitch -= PitchSpeed * dt;
                tilting = true;
            }

            Pitch = MathHelper.Clamp(Pitch, MinPitch, MaxPitch);
        }

        if (!tilting)
        {
            Pitch = MathHelper.Lerp(Pitch, DefaultPitch, MathHelper.Clamp(PitchReturnSpeed * dt, 0f, 1f));
        }

        Vector3 pivot = targetPosition + new Vector3(0f, 0.85f, 0f);

        float cosPitch = MathF.Cos(Pitch);
        Vector3 rayDir = new(
            MathF.Sin(Yaw) * cosPitch,
            MathF.Sin(Pitch),
            MathF.Cos(Yaw) * cosPitch
        );

        float allowedDist = TownMap.GetCameraMaxDistance(pivot, rayDir, BaseDistance, insideWarehouse);

        // Snap inward fast when blocked by a wall, ease outward smoothly when clear
        float zoomSpeed = allowedDist < _currentDistance ? 18f : 7f;
        _currentDistance = MathHelper.Lerp(_currentDistance, allowedDist, MathHelper.Clamp(zoomSpeed * dt, 0f, 1f));

        Vector3 desiredPos = pivot + rayDir * _currentDistance;
        Position = Vector3.Lerp(Position, desiredPos, MathHelper.Clamp(14f * dt, 0f, 1f));
        Target = Vector3.Lerp(Target, pivot, MathHelper.Clamp(16f * dt, 0f, 1f));
        View = Matrix.CreateLookAt(Position, Target, Vector3.Up);
    }
}
