using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace FizzAndFelony.Core;

public static class HumanBodyMeshBuilder
{
    public static void BuildBodyMesh(
        bool isFemale,
        float swing,
        float kneeBendL,
        float kneeBendR,
        out VertexPositionNormalTexture[] outVerts,
        out short[] outIndices)
    {
        var verts = new List<VertexPositionNormalTexture>(1200);
        var indices = new List<short>(4500);

        void AppendIslandTube(
            Vector3[] centers,
            Vector3[] restCenters,
            float[] rx,
            float[] rz,
            float uMin,
            float uMax,
            float vMin,
            float vMax,
            float restYTop,
            float restYBot,
            float restXCenter,
            float restXHalfSpan,
            int slices,
            bool capTop = false,
            bool capBottom = false)
        {
            int rings = centers.Length;
            int stride = slices + 1;
            int baseVert = verts.Count;

            Vector2 ProjectIslandUV(Vector3 restPos, float sinVal)
            {
                float tX = Math.Clamp((restPos.X - restXCenter) / (restXHalfSpan * 2f) + 0.5f, 0.02f, 0.98f);
                float edgeSpread = sinVal * 0.06f;
                float u = MathHelper.Lerp(uMin, uMax, Math.Clamp(tX + edgeSpread, 0.01f, 0.99f));
                float tY = Math.Clamp((restYTop - restPos.Y) / (restYTop - restYBot), 0.01f, 0.99f);
                float v = MathHelper.Lerp(vMin, vMax, tY);
                return new Vector2(u, v);
            }

            for (int r = 0; r < rings; r++)
            {
                Vector3 c = centers[r];
                Vector3 rc = restCenters[r];

                Vector3 tangent = r == 0
                    ? Vector3.Normalize(centers[1] - centers[0])
                    : r == rings - 1
                        ? Vector3.Normalize(centers[r] - centers[r - 1])
                        : Vector3.Normalize(centers[r + 1] - centers[r - 1]);

                Vector3 refUp = MathF.Abs(tangent.Y) > 0.92f ? Vector3.Backward : Vector3.Up;
                Vector3 right = Vector3.Normalize(Vector3.Cross(refUp, tangent));
                Vector3 back = Vector3.Cross(tangent, right);

                for (int s = 0; s <= slices; s++)
                {
                    float uFrac = (float)s / slices;
                    float theta = uFrac * MathHelper.TwoPi;
                    float cos = MathF.Cos(theta);
                    float sin = MathF.Sin(theta);

                    Vector3 offset = right * (cos * rx[r]) + back * (sin * rz[r]);
                    Vector3 restOffset = new(cos * rx[r], 0f, sin * rz[r]);

                    Vector3 pos = c + offset;
                    Vector3 norm = offset.LengthSquared() > 1e-6f ? Vector3.Normalize(offset) : tangent;
                    Vector2 uv = ProjectIslandUV(rc + restOffset, sin);
                    verts.Add(new VertexPositionNormalTexture(pos, norm, uv));
                }
            }

            for (int r = 1; r < rings - 1; r++)
            {
                for (int s = 0; s < slices; s++)
                {
                    int sPrev = (s - 1 + slices) % slices;
                    int sNext = (s + 1) % slices;
                    Vector3 dU = verts[baseVert + r * stride + sNext].Position - verts[baseVert + r * stride + sPrev].Position;
                    Vector3 dV = verts[baseVert + (r + 1) * stride + s].Position - verts[baseVert + (r - 1) * stride + s].Position;
                    Vector3 n = Vector3.Cross(dV, dU);
                    if (n.LengthSquared() > 1e-8f)
                    {
                        var vtx = verts[baseVert + r * stride + s];
                        vtx.Normal = Vector3.Normalize(n);
                        verts[baseVert + r * stride + s] = vtx;
                    }
                }
                var seam = verts[baseVert + r * stride + slices];
                seam.Normal = verts[baseVert + r * stride].Normal;
                verts[baseVert + r * stride + slices] = seam;
            }

            for (int r = 0; r < rings - 1; r++)
            {
                for (int s = 0; s < slices; s++)
                {
                    short a = (short)(baseVert + r * stride + s);
                    short b = (short)(baseVert + (r + 1) * stride + s);
                    short cIdx = (short)(baseVert + (r + 1) * stride + (s + 1));
                    short d = (short)(baseVert + r * stride + (s + 1));
                    indices.AddRange(new short[] { a, b, d, b, cIdx, d });
                }
            }

            if (capTop)
            {
                short topIdx = (short)verts.Count;
                Vector3 topDir = Vector3.Normalize(centers[0] - centers[1]);
                verts.Add(new VertexPositionNormalTexture(centers[0] + topDir * (rx[0] * 0.55f), topDir, ProjectIslandUV(restCenters[0], 0f)));
                for (int s = 0; s < slices; s++)
                    indices.AddRange(new short[] { topIdx, (short)(baseVert + s + 1), (short)(baseVert + s) });
            }

            if (capBottom)
            {
                short botIdx = (short)verts.Count;
                int lastR = rings - 1;
                Vector3 botDir = Vector3.Normalize(centers[lastR] - centers[lastR - 1]);
                verts.Add(new VertexPositionNormalTexture(centers[lastR] + botDir * (rx[lastR] * 0.55f), botDir, ProjectIslandUV(restCenters[lastR], 0f)));
                for (int s = 0; s < slices; s++)
                    indices.AddRange(new short[] { botIdx, (short)(baseVert + lastR * stride + s), (short)(baseVert + lastR * stride + s + 1) });
            }
        }
        float[] ys = { 1.42f, 1.38f, 1.34f, 1.30f, 1.27f, 1.23f, 1.18f, 1.13f, 1.08f, 1.03f, 0.98f, 0.93f, 0.88f, 0.83f, 0.78f, 0.73f };
        float[] rx = isFemale
            ? new[] { 0.048f, 0.049f, 0.053f, 0.072f, 0.118f, 0.156f, 0.164f, 0.156f, 0.146f, 0.134f, 0.125f, 0.128f, 0.144f, 0.166f, 0.170f, 0.140f }
            : new[] { 0.058f, 0.059f, 0.063f, 0.084f, 0.138f, 0.184f, 0.196f, 0.186f, 0.174f, 0.162f, 0.152f, 0.147f, 0.150f, 0.156f, 0.155f, 0.136f };
        float[] rz = isFemale
            ? new[] { 0.048f, 0.048f, 0.051f, 0.064f, 0.084f, 0.100f, 0.110f, 0.114f, 0.108f, 0.098f, 0.090f, 0.090f, 0.100f, 0.116f, 0.120f, 0.104f }
            : new[] { 0.058f, 0.058f, 0.061f, 0.074f, 0.092f, 0.112f, 0.126f, 0.130f, 0.126f, 0.118f, 0.110f, 0.107f, 0.109f, 0.113f, 0.114f, 0.104f };

        var torsoCenters = new Vector3[ys.Length];
        for (int i = 0; i < ys.Length; i++)
            torsoCenters[i] = new Vector3(0f, ys[i], MathF.Sin((ys[i] - 0.73f) / 0.69f * MathHelper.Pi) * -0.015f);

        AppendTorsoFrontAndBack(verts, indices, torsoCenters, rx, rz, isFemale);

        float shoulderX = isFemale ? 0.148f : 0.180f;
        float armR = isFemale ? 0.046f : 0.056f;
        float[] armRx = { armR * 1.15f, armR * 0.96f, armR * 0.80f, armR * 0.68f, armR * 0.55f, armR * 0.62f };
        float[] armRz = { armR * 1.20f, armR * 0.98f, armR * 0.82f, armR * 0.70f, armR * 0.58f, armR * 0.48f };

        for (int side = -1; side <= 1; side += 2)
        {
            float armSwing = side == -1 ? -swing * 0.70f : swing * 0.70f;
            Vector3 shoulderPivot = new(side * shoulderX, 1.20f, 0f);
            Matrix armRot = Matrix.CreateRotationZ(side * 0.07f) * Matrix.CreateRotationX(armSwing);
            Matrix restRot = Matrix.CreateRotationZ(side * 0.07f);

            Vector3[] offsets =
            {
                new(-side * 0.045f, 0.01f, 0f),
                new(0f, -0.08f, 0f),
                new(0f, -0.23f, 0.01f),
                new(0f, -0.35f, -0.02f),
                new(0f, -0.45f, -0.048f),
                new(0f, -0.50f, -0.056f)
            };

            var armCenters = new Vector3[offsets.Length];
            var restCenters = new Vector3[offsets.Length];
            for (int i = 0; i < offsets.Length; i++)
            {
                armCenters[i] = shoulderPivot + Vector3.Transform(offsets[i], armRot);
                restCenters[i] = shoulderPivot + Vector3.Transform(offsets[i], restRot);
            }

            float uMin = side == -1 ? 0.55f : 0.66f;
            float uMax = side == -1 ? 0.65f : 0.76f;
            AppendIslandTube(armCenters, restCenters, armRx, armRz, uMin, uMax, 0.10f, 0.66f, 1.22f, 0.69f, side * shoulderX, 0.09f, slices: 16, capTop: true, capBottom: true);
        }

        float hipSpread = isFemale ? 0.088f : 0.094f;
        float hipR = isFemale ? 0.078f : 0.080f;
        float kneeR = isFemale ? 0.058f : 0.062f;
        float ankleR = isFemale ? 0.043f : 0.047f;
        float[] legRx = { hipR * 0.96f, hipR * 0.88f, kneeR, kneeR * 0.88f, ankleR, ankleR * 1.15f };
        float[] legRz = { hipR * 1.02f, hipR * 0.92f, kneeR * 1.04f, kneeR * 0.92f, ankleR * 1.05f, ankleR * 1.85f };

        for (int side = -1; side <= 1; side += 2)
        {
            float legSwing = side == -1 ? swing : -swing;
            float kneeBend = side == -1 ? kneeBendL : kneeBendR;

            Vector3 hipPivot = new(side * hipSpread, 0.74f, 0.005f);
            Matrix hipRot = Matrix.CreateRotationX(legSwing);
            Vector3 kneeRel = Vector3.Transform(new Vector3(0f, -0.33f, 0f), hipRot);
            Matrix shinRot = Matrix.CreateRotationX(legSwing - kneeBend);
            Vector3 ankleRel = kneeRel + Vector3.Transform(new Vector3(0f, -0.35f, 0f), shinRot);
            Vector3 footRel = ankleRel + Vector3.Transform(new Vector3(0f, -0.045f, -0.04f), shinRot);

            var legCenters = new[]
            {
                hipPivot + Vector3.Transform(new Vector3(0f, 0.03f, 0f), hipRot),
                hipPivot + Vector3.Transform(new Vector3(0f, -0.16f, 0f), hipRot),
                hipPivot + kneeRel,
                hipPivot + Vector3.Lerp(kneeRel, ankleRel, 0.55f),
                hipPivot + ankleRel,
                hipPivot + footRel
            };

            var restLegCenters = new[]
            {
                hipPivot + new Vector3(0f, 0.03f, 0f),
                hipPivot + new Vector3(0f, -0.16f, 0f),
                hipPivot + new Vector3(0f, -0.33f, 0f),
                hipPivot + new Vector3(0f, -0.52f, 0f),
                hipPivot + new Vector3(0f, -0.68f, 0f),
                hipPivot + new Vector3(0f, -0.725f, -0.04f)
            };

            float uMin = side == -1 ? 0.78f : 0.89f;
            float uMax = side == -1 ? 0.88f : 0.99f;
            AppendIslandTube(legCenters, restLegCenters, legRx, legRz, uMin, uMax, 0.10f, 0.95f, 0.78f, 0.00f, side * hipSpread, 0.10f, slices: 18, capTop: true, capBottom: true);
        }

        outVerts = verts.ToArray();
        outIndices = indices.ToArray();
    }
    private static void AppendTorsoFrontAndBack(
        List<VertexPositionNormalTexture> verts,
        List<short> indices,
        Vector3[] centers,
        float[] rx,
        float[] rz,
        bool isFemale)
    {
        const int halfSlices = 14;
        const int stride = halfSlices + 1;
        int rings = centers.Length;

        for (int half = 0; half < 2; half++)
        {
            bool isFront = half == 0;
            float uMin = isFront ? 0.02f : 0.28f;
            float uMax = isFront ? 0.26f : 0.52f;
            int baseVert = verts.Count;

            for (int r = 0; r < rings; r++)
            {
                Vector3 c = centers[r];
                float v = MathHelper.Lerp(0.08f, 0.94f, (float)r / (rings - 1));

                for (int s = 0; s <= halfSlices; s++)
                {
                    float frac = (float)s / halfSlices;
                    float theta = isFront
                        ? MathHelper.Pi + frac * MathHelper.Pi
                        : frac * MathHelper.Pi;

                    float cos = MathF.Cos(theta);
                    float sin = MathF.Sin(theta);
                    Vector3 offset = new(cos * rx[r], 0f, sin * rz[r]);

                    float y = c.Y;
                    if (sin > 0f && y >= 0.73f && y <= 0.87f)
                    {
                        float gluteBand = MathF.Sin((y - 0.73f) / 0.14f * MathHelper.Pi);
                        offset.Z += sin * gluteBand * (0.65f + 0.35f * MathF.Abs(cos)) * (isFemale ? 0.036f : 0.024f);
                    }
                    if (isFemale && sin < -0.15f && y >= 1.05f && y <= 1.21f)
                    {
                        float vBand = MathF.Sin((y - 1.05f) / 0.16f * MathHelper.Pi);
                        float frontFactor = MathF.Pow(-sin, 1.4f);
                        float lobe = MathF.Sin(Math.Clamp(MathF.Abs(cos) * 2.2f, 0.15f, MathHelper.Pi - 0.15f));
                        offset.Z -= vBand * frontFactor * (0.025f + 0.052f * lobe);
                    }

                    Vector3 pos = c + offset;
                    Vector3 norm = offset.LengthSquared() > 1e-6f ? Vector3.Normalize(offset) : Vector3.Forward;

                    float uCenter = (uMin + uMax) * 0.5f;
                    float xScale = (uMax - uMin) * 0.5f / 0.21f;
                    float localX = isFront ? pos.X : -pos.X;
                    float u = Math.Clamp(uCenter + localX * xScale, uMin, uMax);

                    verts.Add(new VertexPositionNormalTexture(pos, norm, new Vector2(u, v)));
                }
            }

            for (int r = 1; r < rings - 1; r++)
            {
                for (int s = 1; s < halfSlices; s++)
                {
                    Vector3 dU = verts[baseVert + r * stride + s + 1].Position - verts[baseVert + r * stride + s - 1].Position;
                    Vector3 dV = verts[baseVert + (r + 1) * stride + s].Position - verts[baseVert + (r - 1) * stride + s].Position;
                    Vector3 n = Vector3.Cross(dV, dU);
                    if (n.LengthSquared() > 1e-8f)
                    {
                        var vtx = verts[baseVert + r * stride + s];
                        vtx.Normal = Vector3.Normalize(n);
                        verts[baseVert + r * stride + s] = vtx;
                    }
                }
            }

            for (int r = 0; r < rings - 1; r++)
            {
                for (int s = 0; s < halfSlices; s++)
                {
                    short a = (short)(baseVert + r * stride + s);
                    short b = (short)(baseVert + (r + 1) * stride + s);
                    short cIdx = (short)(baseVert + (r + 1) * stride + (s + 1));
                    short d = (short)(baseVert + r * stride + (s + 1));
                    indices.AddRange(new short[] { a, b, d, b, cIdx, d });
                }
            }
        }
    }
}
