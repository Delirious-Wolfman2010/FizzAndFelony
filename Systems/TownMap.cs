using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace FizzAndFelony.Systems;

public record BuildingBlock(Vector3 Center, Vector3 Size, Color Tint, bool IsWarehouse = false);
public record BuildingDoor(Vector3 Position, float RotationY, bool IsWarehouseDoor = false);

public static class TownMap
{
    public const float HalfTownSize = 34f;
    public const float HalfWarehouseSize = 6f;

    public static readonly Vector3 WarehouseOutsideDoorPos = new(-22f, 0f, -17.95f);
    public static readonly Vector3 WarehouseInsideExitPos = new(0f, 0f, 5.4f);
    public static readonly Vector3 CauldronPos = new(-2.5f, 0f, -2.5f);

    public static readonly List<BuildingBlock> Buildings = new();
    public static readonly List<BuildingDoor> Doors = new();
    public static readonly List<Vector3> WarehouseCrates = new();

    public static void Initialize()
    {
        Buildings.Clear();
        Doors.Clear();
        WarehouseCrates.Clear();

        Buildings.Add(new BuildingBlock(new Vector3(-22f, 0f, -22f), new Vector3(11f, 5.0f, 8f), new Color(115, 125, 135), IsWarehouse: true));
        Doors.Add(new BuildingDoor(WarehouseOutsideDoorPos, 0f, IsWarehouseDoor: true));

        AddCityBuilding(new Vector3(-6f, 0f, -22f), new Vector3(11f, 6.5f, 11f), new Color(165, 155, 150));
        AddCityBuilding(new Vector3(16f, 0f, -22f), new Vector3(13f, 8.0f, 11f), new Color(145, 160, 175));

        AddCityBuilding(new Vector3(-22f, 0f, -2f), new Vector3(11f, 5.5f, 11f), new Color(175, 150, 140));
        AddCityBuilding(new Vector3(-2f, 0f, -2f), new Vector3(11f, 7.0f, 11f), new Color(155, 155, 165));
        AddCityBuilding(new Vector3(18f, 0f, -2f), new Vector3(11f, 6.0f, 11f), new Color(170, 165, 150));

        AddCityBuilding(new Vector3(-22f, 0f, 18f), new Vector3(12f, 6.0f, 11f), new Color(150, 165, 160));
        AddCityBuilding(new Vector3(-2f, 0f, 18f), new Vector3(11f, 8.5f, 11f), new Color(165, 150, 165));
        AddCityBuilding(new Vector3(18f, 0f, 18f), new Vector3(12f, 5.5f, 11f), new Color(160, 155, 145));

        WarehouseCrates.Add(new Vector3(3.5f, 0f, -3.5f));
        WarehouseCrates.Add(new Vector3(4.5f, 0f, -3.5f));
        WarehouseCrates.Add(new Vector3(3.5f, 0f, -2.4f));
    }

    private static void AddCityBuilding(Vector3 center, Vector3 size, Color tint)
    {
        Buildings.Add(new BuildingBlock(center, size, tint));
        Doors.Add(new BuildingDoor(center + new Vector3(0f, 0f, size.Z * 0.5f + 0.03f), 0f));
    }

    public static bool CollidesWithWall(Vector3 pos, float radius, bool insideWarehouse)
    {
        if (insideWarehouse)
        {
            float limit = HalfWarehouseSize - radius;
            if (pos.X < -limit || pos.X > limit || pos.Z < -limit || pos.Z > limit)
                return true;

            // Solid Cauldron collision (cylinder radius 0.64)
            float dx = pos.X - CauldronPos.X;
            float dz = pos.Z - CauldronPos.Z;
            float minCauldronDist = 0.64f + radius;
            if (dx * dx + dz * dz < minCauldronDist * minCauldronDist)
                return true;

            // Solid Crate collision (0.95 x 0.95 boxes)
            float crateHalf = 0.48f + radius;
            foreach (var crate in WarehouseCrates)
            {
                if (MathF.Abs(pos.X - crate.X) < crateHalf && MathF.Abs(pos.Z - crate.Z) < crateHalf)
                    return true;
            }

            return false;
        }

        if (pos.X < -HalfTownSize + radius || pos.X > HalfTownSize - radius ||
            pos.Z < -HalfTownSize + radius || pos.Z > HalfTownSize - radius)
            return true;

        foreach (var b in Buildings)
        {
            float halfW = b.Size.X * 0.5f + radius;
            float halfD = b.Size.Z * 0.5f + radius;

            if (pos.X > b.Center.X - halfW && pos.X < b.Center.X + halfW &&
                pos.Z > b.Center.Z - halfD && pos.Z < b.Center.Z + halfD)
            {
                return true;
            }
        }
        return false;
    }

    public static float GetCameraMaxDistance(Vector3 origin, Vector3 direction, float desiredDistance, bool insideWarehouse)
    {
        float safeDist = desiredDistance;
        const float margin = 0.45f;
        Ray ray = new(origin, direction);

        if (insideWarehouse)
        {
            if (MathF.Abs(direction.X) > 0.001f)
            {
                float wallX = direction.X > 0 ? HalfWarehouseSize : -HalfWarehouseSize;
                float t = (wallX - origin.X) / direction.X;
                if (t > 0f && t - margin < safeDist)
                    safeDist = MathF.Max(1.2f, t - margin);
            }
            if (MathF.Abs(direction.Z) > 0.001f)
            {
                float wallZ = direction.Z > 0 ? HalfWarehouseSize : -HalfWarehouseSize;
                float t = (wallZ - origin.Z) / direction.Z;
                if (t > 0f && t - margin < safeDist)
                    safeDist = MathF.Max(1.2f, t - margin);
            }
            return safeDist;
        }

        foreach (var b in Buildings)
        {
            float halfW = b.Size.X * 0.5f;
            float halfD = b.Size.Z * 0.5f;
            BoundingBox box = new(
                new Vector3(b.Center.X - halfW, 0f, b.Center.Z - halfD),
                new Vector3(b.Center.X + halfW, b.Size.Y, b.Center.Z + halfD)
            );

            float? hit = ray.Intersects(box);
            if (hit.HasValue && hit.Value - margin < safeDist)
            {
                safeDist = MathF.Max(1.2f, hit.Value - margin);
            }
        }

        return safeDist;
    }
}
