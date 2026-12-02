using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using FizzAndFelony.Systems;

namespace FizzAndFelony.Core;

public class Camera3D
{
    public Vector3 Position { get; private set; }
    public Vector3 Target { get; private set; }
    public Matrix View { get; private set; }
    public Matrix Projection { get; private set; }

    public float Yaw { get; private set; } = 0f;
    public float Pitch { get; private set; } = DefaultPitch;
    public bool IsFirstPerson { get; private set; } = false;

    private const float BaseDistance = 8.8f;
    private const float EyeHeight = 1.52f;
    private const float YawSpeed = 2.2f;
    private const float PitchSpeed = 1.6f;
    private const float PitchReturnSpeed = 5.0f;

    private const float BaseMouseSensitivityX = 0.0045f;
    private const float BaseMouseSensitivityY = 0.0045f;
    private const float MousePitchResetDelay = 5.0f;

    private static readonly float DefaultPitch = MathHelper.ToRadians(15f);
    private static readonly float MinPitchThirdPerson = MathHelper.ToRadians(5f);
    private static readonly float MaxPitchThirdPerson = MathHelper.ToRadians(80f);
    private static readonly float MinPitchFirstPerson = MathHelper.ToRadians(-75f);
    private static readonly float MaxPitchFirstPerson = MathHelper.ToRadians(82f);

    private float _currentDistance = BaseDistance;
    private float _mousePitchIdleTimer = MousePitchResetDelay;

    public Vector3 ForwardXZ => new(-MathF.Sin(Yaw), 0f, -MathF.Cos(Yaw));
    public Vector3 RightXZ => new(MathF.Cos(Yaw), 0f, -MathF.Sin(Yaw));

    public Camera3D(float aspectRatio)
    {
        Projection = Matrix.CreatePerspectiveFieldOfView(
            MathHelper.ToRadians(55f),
            aspectRatio,
            0.08f,
            180f
        );
        Update(Vector3.Zero, 1f, insideWarehouse: true, lockInput: true);
    }

    public void ToggleFirstPerson()
    {
        IsFirstPerson = !IsFirstPerson;
        Pitch = IsFirstPerson ? 0f : DefaultPitch;
        _mousePitchIdleTimer = MousePitchResetDelay;
    }

    public void Update(Vector3 targetPosition, float dt, bool insideWarehouse, bool lockInput = false)
    {
        bool manualTilting = false;

        if (!lockInput)
        {
            if (InputManager.IsKeyPressed(Keys.V) ||
                InputManager.IsButtonPressed(Buttons.LeftShoulder) ||
                InputManager.IsButtonPressed(Buttons.RightStick))
            {
                ToggleFirstPerson();
            }

            if (KeybindManager.IsActionDown(GameAction.CameraLeft)) Yaw += YawSpeed * dt;
            if (KeybindManager.IsActionDown(GameAction.CameraRight)) Yaw -= YawSpeed * dt;

            if (KeybindManager.IsActionDown(GameAction.CameraUp))
            {
                Pitch += PitchSpeed * dt;
                manualTilting = true;
                _mousePitchIdleTimer = MousePitchResetDelay;
            }
            if (KeybindManager.IsActionDown(GameAction.CameraDown))
            {
                Pitch -= PitchSpeed * dt;
                manualTilting = true;
                _mousePitchIdleTimer = MousePitchResetDelay;
            }

            Vector2 rightStick = InputManager.RightStick;
            if (rightStick != Vector2.Zero)
            {
                float stickSens = 2.6f * SettingsManager.MouseSensitivity;
                Yaw -= rightStick.X * stickSens * dt;
                Pitch += rightStick.Y * (stickSens * 0.75f) * dt;
                if (MathF.Abs(rightStick.Y) > 0.05f)
                {
                    manualTilting = true;
                    _mousePitchIdleTimer = 0f;
                }
            }

            if (InputManager.IsCursorLocked)
            {
                int mouseDeltaX = InputManager.MouseDeltaX;
                int mouseDeltaY = InputManager.MouseDeltaY;

                float sensX = BaseMouseSensitivityX * SettingsManager.MouseSensitivity;
                float sensY = BaseMouseSensitivityY * SettingsManager.MouseSensitivity;

                if (mouseDeltaX != 0)
                    Yaw -= mouseDeltaX * sensX;

                if (mouseDeltaY != 0)
                {
                    Pitch += -mouseDeltaY * sensY;
                    _mousePitchIdleTimer = 0f;
                }
            }

            float minP = IsFirstPerson ? MinPitchFirstPerson : MinPitchThirdPerson;
            float maxP = IsFirstPerson ? MaxPitchFirstPerson : MaxPitchThirdPerson;
            Pitch = MathHelper.Clamp(Pitch, minP, maxP);
        }

        if (!IsFirstPerson)
        {
            if (_mousePitchIdleTimer < MousePitchResetDelay)
                _mousePitchIdleTimer += dt;

            if (!manualTilting && _mousePitchIdleTimer >= MousePitchResetDelay)
                Pitch = MathHelper.Lerp(Pitch, DefaultPitch, MathHelper.Clamp(PitchReturnSpeed * dt, 0f, 1f));
        }

        if (IsFirstPerson)
        {
            Vector3 eyePos = targetPosition + new Vector3(0f, EyeHeight, 0f);
            float cosP = MathF.Cos(Pitch);
            Vector3 lookDir = new(
                -MathF.Sin(Yaw) * cosP,
                MathF.Sin(Pitch),
                -MathF.Cos(Yaw) * cosP
            );

            Position = eyePos;
            Target = eyePos + lookDir * 10f;
            View = Matrix.CreateLookAt(Position, Target, Vector3.Up);
            return;
        }

        Vector3 pivot = targetPosition + new Vector3(0f, 0.85f, 0f);

        float cosPitch = MathF.Cos(Pitch);
        Vector3 rayDir = new(
            MathF.Sin(Yaw) * cosPitch,
            MathF.Sin(Pitch),
            MathF.Cos(Yaw) * cosPitch
        );

        float allowedDist = TownMap.GetCameraMaxDistance(pivot, rayDir, BaseDistance, insideWarehouse);

        float zoomSpeed = allowedDist < _currentDistance ? 18f : 7f;
        _currentDistance = MathHelper.Lerp(_currentDistance, allowedDist, MathHelper.Clamp(zoomSpeed * dt, 0f, 1f));

        Vector3 desiredPos = pivot + rayDir * _currentDistance;
        Position = Vector3.Lerp(Position, desiredPos, MathHelper.Clamp(14f * dt, 0f, 1f));
        Target = Vector3.Lerp(Target, pivot, MathHelper.Clamp(16f * dt, 0f, 1f));
        View = Matrix.CreateLookAt(Position, Target, Vector3.Up);
    }
}
