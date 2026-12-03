using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace FizzAndFelony.Core;

public enum SurfaceMaterial
{
    Matte,      // Wood crates, brick walls, asphalt, concrete, clothing (zero plastic glare)
    Satin,      // Painted doors, skin, hair
    Metal,      // Aluminum soda cans, cast-iron cauldron
    Emissive    // Glowing fizz, neon signs
}

public class Renderer3D
{
    private readonly GraphicsDevice _graphicsDevice;
    private readonly BasicEffect _worldEffect;
    private readonly BasicEffect _skyEffect;
    private readonly Texture2D _whiteTex;
    private readonly Texture2D _cloudSkyTex;

    private readonly VertexPositionNormalTexture[] _wallVertices;
    private readonly VertexPositionNormalTexture[] _centeredPlaneVertices;
    private readonly short[] _quadIndices = { 0, 1, 2, 2, 1, 3 };

    private readonly VertexPositionNormalTexture[] _cubeVertices;
    private readonly short[] _cubeIndices;

    private readonly VertexPositionNormalTexture[] _cylVertices;
    private readonly short[] _cylIndices;
    private readonly VertexPositionNormalTexture[] _sphereVertices;
    private readonly short[] _sphereIndices;

    public Renderer3D(GraphicsDevice graphicsDevice)
    {
        _graphicsDevice = graphicsDevice;

        _whiteTex = new Texture2D(graphicsDevice, 1, 1);
        _whiteTex.SetData(new[] { Color.White });

        _cloudSkyTex = CreateSkyCloudTexture(graphicsDevice);

        _worldEffect = new BasicEffect(graphicsDevice)
        {
            TextureEnabled = true,
            LightingEnabled = true
        };
        _worldEffect.EnableDefaultLighting();
        _worldEffect.AmbientLightColor = new Vector3(0.55f, 0.58f, 0.64f);
        _worldEffect.DirectionalLight1.Enabled = false;
        _worldEffect.DirectionalLight2.Enabled = false;

        _skyEffect = new BasicEffect(graphicsDevice)
        {
            TextureEnabled = true,
            LightingEnabled = false
        };

        _wallVertices = new[]
        {
            new VertexPositionNormalTexture(new Vector3(-0.5f, 1f, 0f), Vector3.Backward, new Vector2(0f, 0f)),
            new VertexPositionNormalTexture(new Vector3( 0.5f, 1f, 0f), Vector3.Backward, new Vector2(1f, 0f)),
            new VertexPositionNormalTexture(new Vector3(-0.5f, 0f, 0f), Vector3.Backward, new Vector2(0f, 1f)),
            new VertexPositionNormalTexture(new Vector3( 0.5f, 0f, 0f), Vector3.Backward, new Vector2(1f, 1f))
        };

        _centeredPlaneVertices = new[]
        {
            new VertexPositionNormalTexture(new Vector3(-0.5f, 0f, -0.5f), Vector3.Up, new Vector2(0f, 0f)),
            new VertexPositionNormalTexture(new Vector3( 0.5f, 0f, -0.5f), Vector3.Up, new Vector2(1f, 0f)),
            new VertexPositionNormalTexture(new Vector3(-0.5f, 0f,  0.5f), Vector3.Up, new Vector2(0f, 1f)),
            new VertexPositionNormalTexture(new Vector3( 0.5f, 0f,  0.5f), Vector3.Up, new Vector2(1f, 1f))
        };

        BuildUnitCube(out _cubeVertices, out _cubeIndices);
        BuildUnitCylinder(16, out _cylVertices, out _cylIndices);
        BuildUnitSphere(20, 28, out _sphereVertices, out _sphereIndices);
    }

    private static Texture2D CreateSkyCloudTexture(GraphicsDevice device)
    {
        const int w = 256;
        const int h = 128;
        Texture2D tex = new(device, w, h);
        Color[] data = new Color[w * h];

        float Hash(int x, int y)
        {
            x = ((x % w) + w) % w;
            y = Math.Clamp(y, 0, h - 1);
            int n = x * 374761393 + y * 668265263;
            n = (n ^ (n >> 13)) * 1274126177;
            return ((n ^ (n >> 16)) & 0x7fffffff) / (float)int.MaxValue;
        }

        float ValueNoise(float fx, float fy)
        {
            int x0 = (int)MathF.Floor(fx);
            int y0 = (int)MathF.Floor(fy);
            float tx = fx - x0;
            float ty = fy - y0;
            tx = tx * tx * (3f - 2f * tx);
            ty = ty * ty * (3f - 2f * ty);

            float a = Hash(x0, y0);
            float b = Hash(x0 + 1, y0);
            float c = Hash(x0, y0 + 1);
            float d = Hash(x0 + 1, y0 + 1);
            return MathHelper.Lerp(MathHelper.Lerp(a, b, tx), MathHelper.Lerp(c, d, tx), ty);
        }

        for (int y = 0; y < h; y++)
        {
            float v = (float)y / h;
            for (int x = 0; x < w; x++)
            {
                float n = ValueNoise(x * 0.05f, y * 0.08f) * 0.6f +
                          ValueNoise(x * 0.12f, y * 0.18f) * 0.3f +
                          ValueNoise(x * 0.25f, y * 0.35f) * 0.1f;

                float horizonMask = MathHelper.Clamp(1f - v * 1.15f, 0f, 1f);
                float cloud = MathHelper.Clamp((n - 0.52f) * 3.6f * horizonMask, 0f, 1f);
                byte alpha = (byte)(cloud * 210);
                data[y * w + x] = Color.FromNonPremultiplied(255, 255, 255, alpha);
            }
        }

        tex.SetData(data);
        return tex;
    }

    private void ApplyMaterial(SurfaceMaterial mat, Vector3? emissive = null)
    {
        switch (mat)
        {
            case SurfaceMaterial.Matte:
                _worldEffect.SpecularColor = Vector3.Zero;
                _worldEffect.SpecularPower = 1f;
                break;
            case SurfaceMaterial.Satin:
                _worldEffect.SpecularColor = new Vector3(0.14f, 0.14f, 0.14f);
                _worldEffect.SpecularPower = 12f;
                break;
            case SurfaceMaterial.Metal:
                _worldEffect.SpecularColor = new Vector3(0.75f, 0.78f, 0.85f);
                _worldEffect.SpecularPower = 48f;
                break;
            case SurfaceMaterial.Emissive:
                _worldEffect.SpecularColor = Vector3.Zero;
                _worldEffect.SpecularPower = 1f;
                break;
        }
        _worldEffect.EmissiveColor = emissive ?? Vector3.Zero;
    }
    private static void BuildUnitCube(out VertexPositionNormalTexture[] verts, out short[] indices)
    {
        var vList = new List<VertexPositionNormalTexture>(24);
        var iList = new List<short>(36);

        void AddFace(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector3 normal)
        {
            short start = (short)vList.Count;
            vList.Add(new VertexPositionNormalTexture(p0, normal, new Vector2(0f, 0f)));
            vList.Add(new VertexPositionNormalTexture(p1, normal, new Vector2(1f, 0f)));
            vList.Add(new VertexPositionNormalTexture(p2, normal, new Vector2(0f, 1f)));
            vList.Add(new VertexPositionNormalTexture(p3, normal, new Vector2(1f, 1f)));
            iList.AddRange(new short[] { start, (short)(start + 1), (short)(start + 2), (short)(start + 2), (short)(start + 1), (short)(start + 3) });
        }

        AddFace(new(-0.5f,  0.5f,  0.5f), new( 0.5f,  0.5f,  0.5f), new(-0.5f, -0.5f,  0.5f), new( 0.5f, -0.5f,  0.5f), Vector3.Backward);
        AddFace(new( 0.5f,  0.5f, -0.5f), new(-0.5f,  0.5f, -0.5f), new( 0.5f, -0.5f, -0.5f), new(-0.5f, -0.5f, -0.5f), Vector3.Forward);
        AddFace(new(-0.5f,  0.5f, -0.5f), new(-0.5f,  0.5f,  0.5f), new(-0.5f, -0.5f, -0.5f), new(-0.5f, -0.5f,  0.5f), Vector3.Left);
        AddFace(new( 0.5f,  0.5f,  0.5f), new( 0.5f,  0.5f, -0.5f), new( 0.5f, -0.5f,  0.5f), new( 0.5f, -0.5f, -0.5f), Vector3.Right);
        AddFace(new(-0.5f,  0.5f, -0.5f), new( 0.5f,  0.5f, -0.5f), new(-0.5f,  0.5f,  0.5f), new( 0.5f,  0.5f,  0.5f), Vector3.Up);
        AddFace(new(-0.5f, -0.5f,  0.5f), new( 0.5f, -0.5f,  0.5f), new(-0.5f, -0.5f, -0.5f), new( 0.5f, -0.5f, -0.5f), Vector3.Down);

        verts = vList.ToArray();
        indices = iList.ToArray();
    }

    private static void BuildUnitCylinder(int segments, out VertexPositionNormalTexture[] verts, out short[] indices)
    {
        var vList = new List<VertexPositionNormalTexture>();
        var iList = new List<short>();

        for (int i = 0; i <= segments; i++)
        {
            float u = (float)i / segments;
            float angle = u * MathHelper.TwoPi;
            float x = MathF.Cos(angle) * 0.5f;
            float z = MathF.Sin(angle) * 0.5f;
            Vector3 normal = Vector3.Normalize(new Vector3(x, 0f, z));

            vList.Add(new VertexPositionNormalTexture(new Vector3(x,  0.5f, z), normal, new Vector2(u, 0f)));
            vList.Add(new VertexPositionNormalTexture(new Vector3(x, -0.5f, z), normal, new Vector2(u, 1f)));
        }

        for (int i = 0; i < segments; i++)
        {
            short t0 = (short)(i * 2);
            short b0 = (short)(i * 2 + 1);
            short t1 = (short)((i + 1) * 2);
            short b1 = (short)((i + 1) * 2 + 1);
            iList.AddRange(new short[] { t0, t1, b0, b0, t1, b1 });
        }

        short topCenter = (short)vList.Count;
        vList.Add(new VertexPositionNormalTexture(new Vector3(0f, 0.5f, 0f), Vector3.Up, new Vector2(0.5f, 0.5f)));
        short botCenter = (short)vList.Count;
        vList.Add(new VertexPositionNormalTexture(new Vector3(0f, -0.5f, 0f), Vector3.Down, new Vector2(0.5f, 0.5f)));

        for (int i = 0; i < segments; i++)
        {
            float a0 = (float)i / segments * MathHelper.TwoPi;
            float a1 = (float)(i + 1) / segments * MathHelper.TwoPi;
            Vector3 p0Top = new(MathF.Cos(a0) * 0.5f, 0.5f, MathF.Sin(a0) * 0.5f);
            Vector3 p1Top = new(MathF.Cos(a1) * 0.5f, 0.5f, MathF.Sin(a1) * 0.5f);

            short v0 = (short)vList.Count;
            vList.Add(new VertexPositionNormalTexture(p0Top, Vector3.Up, Vector2.Zero));
            vList.Add(new VertexPositionNormalTexture(p1Top, Vector3.Up, Vector2.One));
            iList.AddRange(new short[] { topCenter, v0, (short)(v0 + 1) });

            Vector3 p0Bot = new(p0Top.X, -0.5f, p0Top.Z);
            Vector3 p1Bot = new(p1Top.X, -0.5f, p1Top.Z);
            short vb0 = (short)vList.Count;
            vList.Add(new VertexPositionNormalTexture(p0Bot, Vector3.Down, Vector2.Zero));
            vList.Add(new VertexPositionNormalTexture(p1Bot, Vector3.Down, Vector2.One));
            iList.AddRange(new short[] { botCenter, (short)(vb0 + 1), vb0 });
        }

        verts = vList.ToArray();
        indices = iList.ToArray();
    }

    private static void BuildUnitSphere(int stacks, int slices, out VertexPositionNormalTexture[] verts, out short[] indices)
    {
        var vList = new List<VertexPositionNormalTexture>();
        var iList = new List<short>();

        for (int i = 0; i <= stacks; i++)
        {
            float v = (float)i / stacks;
            float phi = v * MathHelper.Pi;
            float y = MathF.Cos(phi) * 0.5f;
            float r = MathF.Sin(phi) * 0.5f;

            for (int j = 0; j <= slices; j++)
            {
                float u = (float)j / slices;
                float theta = u * MathHelper.TwoPi;
                float x = r * MathF.Cos(theta);
                float z = r * MathF.Sin(theta);
                Vector3 pos = new(x, y, z);
                vList.Add(new VertexPositionNormalTexture(pos, Vector3.Normalize(pos), new Vector2(u, v)));
            }
        }

        int stride = slices + 1;
        for (int i = 0; i < stacks; i++)
        {
            for (int j = 0; j < slices; j++)
            {
                short a = (short)(i * stride + j);
                short b = (short)((i + 1) * stride + j);
                short c = (short)((i + 1) * stride + (j + 1));
                short d = (short)(i * stride + (j + 1));
                iList.AddRange(new short[] { a, b, d, b, c, d });
            }
        }

        verts = vList.ToArray();
        indices = iList.ToArray();
    }
    public void Begin(Camera3D camera, float daylightFactor = 1f, bool insideWarehouse = false)
    {
        _graphicsDevice.DepthStencilState = DepthStencilState.Default;
        _graphicsDevice.BlendState = BlendState.AlphaBlend;
        _graphicsDevice.RasterizerState = RasterizerState.CullNone;
        _graphicsDevice.SamplerStates[0] = SamplerState.LinearWrap;

        _worldEffect.View = camera.View;
        _worldEffect.Projection = camera.Projection;
        _skyEffect.View = camera.View;
        _skyEffect.Projection = camera.Projection;

        if (insideWarehouse)
        {
            _worldEffect.AmbientLightColor = new Vector3(0.56f, 0.58f, 0.62f);
            _worldEffect.DirectionalLight0.DiffuseColor = new Vector3(0.55f, 0.56f, 0.60f);
            _worldEffect.DirectionalLight0.Direction = Vector3.Normalize(new Vector3(-0.3f, -1f, -0.2f));
        }
        else
        {
            Vector3 dayAmbient = new(0.55f, 0.58f, 0.64f);
            Vector3 nightAmbient = new(0.18f, 0.22f, 0.34f);
            _worldEffect.AmbientLightColor = Vector3.Lerp(nightAmbient, dayAmbient, daylightFactor);

            Vector3 daySun = new(0.85f, 0.82f, 0.76f);
            Vector3 moonLight = new(0.22f, 0.28f, 0.45f);
            _worldEffect.DirectionalLight0.DiffuseColor = Vector3.Lerp(moonLight, daySun, daylightFactor);
            _worldEffect.DirectionalLight0.Direction = Vector3.Normalize(new Vector3(-0.4f, -0.85f, -0.35f));
        }

        ApplyMaterial(SurfaceMaterial.Matte);
    }

    public void DrawSkyBox3D(Camera3D camera, Color skyTint, Color cloudTint, float cloudScrollU, float timeOfDay)
    {
        _graphicsDevice.Clear(ClearOptions.Target, skyTint, 1f, 0);
        _graphicsDevice.DepthStencilState = DepthStencilState.None;
        _graphicsDevice.BlendState = BlendState.AlphaBlend;
        _graphicsDevice.SamplerStates[0] = SamplerState.LinearWrap;

        Vector3 cam = camera.Position;

        _skyEffect.Texture = _cloudSkyTex;
        _skyEffect.DiffuseColor = cloudTint.ToVector3();
        _skyEffect.Alpha = 1f;
        _skyEffect.World = Matrix.CreateScale(150f, 95f, 150f) *
                           Matrix.CreateRotationY(cloudScrollU * MathHelper.TwoPi) *
                           Matrix.CreateTranslation(cam.X, -8f, cam.Z);

        foreach (EffectPass pass in _skyEffect.CurrentTechnique.Passes)
        {
            pass.Apply();
            _graphicsDevice.DrawUserIndexedPrimitives(PrimitiveType.TriangleList, _sphereVertices, 0, _sphereVertices.Length, _sphereIndices, 0, _sphereIndices.Length / 3);
        }

        float sunAngle = (timeOfDay - 0.20f) * MathHelper.TwoPi;
        Vector3 sunOffset = new Vector3(MathF.Cos(sunAngle) * 65f, MathF.Sin(sunAngle) * 42f + 16f, -55f);
        Vector3 moonOffset = new Vector3(-MathF.Cos(sunAngle) * 65f, -MathF.Sin(sunAngle) * 42f + 16f, -55f);

        _skyEffect.Texture = _whiteTex;

        if (sunOffset.Y > 2f)
        {
            _skyEffect.DiffuseColor = new Vector3(1.0f, 0.80f, 0.30f);
            _skyEffect.Alpha = 0.28f;
            _skyEffect.World = Matrix.CreateScale(11.5f) * Matrix.CreateTranslation(cam + sunOffset);
            foreach (EffectPass pass in _skyEffect.CurrentTechnique.Passes)
            {
                pass.Apply();
                _graphicsDevice.DrawUserIndexedPrimitives(PrimitiveType.TriangleList, _sphereVertices, 0, _sphereVertices.Length, _sphereIndices, 0, _sphereIndices.Length / 3);
            }

            _skyEffect.DiffuseColor = new Vector3(1.0f, 0.95f, 0.65f);
            _skyEffect.Alpha = 1f;
            _skyEffect.World = Matrix.CreateScale(7.5f) * Matrix.CreateTranslation(cam + sunOffset);
            foreach (EffectPass pass in _skyEffect.CurrentTechnique.Passes)
            {
                pass.Apply();
                _graphicsDevice.DrawUserIndexedPrimitives(PrimitiveType.TriangleList, _sphereVertices, 0, _sphereVertices.Length, _sphereIndices, 0, _sphereIndices.Length / 3);
            }
        }

        if (moonOffset.Y > 2f)
        {
            _skyEffect.DiffuseColor = new Vector3(0.88f, 0.93f, 1.0f);
            _skyEffect.Alpha = 1f;
            _skyEffect.World = Matrix.CreateScale(6.0f) * Matrix.CreateTranslation(cam + moonOffset);
            foreach (EffectPass pass in _skyEffect.CurrentTechnique.Passes)
            {
                pass.Apply();
                _graphicsDevice.DrawUserIndexedPrimitives(PrimitiveType.TriangleList, _sphereVertices, 0, _sphereVertices.Length, _sphereIndices, 0, _sphereIndices.Length / 3);
            }
        }

        _graphicsDevice.DepthStencilState = DepthStencilState.Default;
    }

    public void DrawBox3D(Matrix world, Color tint, Texture2D texture = null, SurfaceMaterial material = SurfaceMaterial.Matte, Vector3? emissive = null)
    {
        ApplyMaterial(material, emissive);
        _worldEffect.World = world;
        _worldEffect.Texture = texture ?? _whiteTex;
        _worldEffect.DiffuseColor = tint.ToVector3();
        _worldEffect.Alpha = tint.A / 255f;

        foreach (EffectPass pass in _worldEffect.CurrentTechnique.Passes)
        {
            pass.Apply();
            _graphicsDevice.DrawUserIndexedPrimitives(
                PrimitiveType.TriangleList,
                _cubeVertices, 0, _cubeVertices.Length,
                _cubeIndices, 0, _cubeIndices.Length / 3
            );
        }
        ApplyMaterial(SurfaceMaterial.Matte);
    }

    public void DrawCylinder3D(Matrix world, Color tint, Texture2D texture = null, SurfaceMaterial material = SurfaceMaterial.Matte, Vector3? emissive = null)
    {
        ApplyMaterial(material, emissive);
        _worldEffect.World = world;
        _worldEffect.Texture = texture ?? _whiteTex;
        _worldEffect.DiffuseColor = tint.ToVector3();
        _worldEffect.Alpha = tint.A / 255f;

        foreach (EffectPass pass in _worldEffect.CurrentTechnique.Passes)
        {
            pass.Apply();
            _graphicsDevice.DrawUserIndexedPrimitives(
                PrimitiveType.TriangleList,
                _cylVertices, 0, _cylVertices.Length,
                _cylIndices, 0, _cylIndices.Length / 3
            );
        }
        ApplyMaterial(SurfaceMaterial.Matte);
    }

    public void DrawSphere3D(Matrix world, Color tint, SurfaceMaterial material = SurfaceMaterial.Satin, Vector3? emissive = null)
    {
        ApplyMaterial(material, emissive);
        _worldEffect.World = world;
        _worldEffect.Texture = _whiteTex;
        _worldEffect.DiffuseColor = tint.ToVector3();
        _worldEffect.Alpha = tint.A / 255f;

        foreach (EffectPass pass in _worldEffect.CurrentTechnique.Passes)
        {
            pass.Apply();
            _graphicsDevice.DrawUserIndexedPrimitives(
                PrimitiveType.TriangleList,
                _sphereVertices, 0, _sphereVertices.Length,
                _sphereIndices, 0, _sphereIndices.Length / 3
            );
        }
        ApplyMaterial(SurfaceMaterial.Matte);
    }

    private void DrawCapsule3D(Vector3 start, Vector3 end, float radiusX, float radiusZ, Matrix parent, Color tint, SurfaceMaterial mat = SurfaceMaterial.Matte, Vector3? emissive = null)
    {
        Vector3 diff = end - start;
        float len = diff.Length();
        Vector3 mid = (start + end) * 0.5f;

        Matrix rot = Matrix.Identity;
        if (len > 0.0001f)
        {
            Vector3 dir = diff / len;
            Vector3 axis = Vector3.Cross(Vector3.Up, dir);
            float dot = Math.Clamp(Vector3.Dot(Vector3.Up, dir), -1f, 1f);
            float angle = MathF.Acos(dot);
            if (axis.LengthSquared() > 0.00001f)
                rot = Matrix.CreateFromAxisAngle(Vector3.Normalize(axis), angle);
            else if (dot < 0f)
                rot = Matrix.CreateRotationX(MathHelper.Pi);
        }

        if (len > 0.001f)
        {
            Matrix cylWorld = Matrix.CreateScale(radiusX * 2f, len, radiusZ * 2f) * rot * Matrix.CreateTranslation(mid) * parent;
            DrawCylinder3D(cylWorld, tint, material: mat, emissive: emissive);
        }

        Matrix capScale = Matrix.CreateScale(radiusX * 2f, radiusX * 2f, radiusZ * 2f);
        DrawSphere3D(capScale * rot * Matrix.CreateTranslation(start) * parent, tint, mat, emissive);
        DrawSphere3D(capScale * rot * Matrix.CreateTranslation(end) * parent, tint, mat, emissive);
    }

    private void DrawContinuousLimb3D(
        Vector3[] joints,
        float[] radiiX,
        float[] radiiZ,
        Matrix parent,
        Color tint,
        SurfaceMaterial mat = SurfaceMaterial.Matte,
        Vector3? emissive = null,
        int slices = 20)
    {
        int rings = joints.Length;
        int stride = slices + 1;
        var verts = new VertexPositionNormalTexture[rings * stride + 2];
        var indices = new short[(rings - 1) * slices * 6 + slices * 6];

        for (int r = 0; r < rings; r++)
        {
            Vector3 tangent = r == 0
                ? Vector3.Normalize(joints[1] - joints[0])
                : r == rings - 1
                    ? Vector3.Normalize(joints[r] - joints[r - 1])
                    : Vector3.Normalize(joints[r + 1] - joints[r - 1]);

            Vector3 refUp = MathF.Abs(tangent.Y) > 0.95f ? Vector3.Backward : Vector3.Up;
            Vector3 right = Vector3.Normalize(Vector3.Cross(refUp, tangent));
            Vector3 forward = Vector3.Cross(tangent, right);

            for (int s = 0; s <= slices; s++)
            {
                float u = (float)s / slices;
                float theta = u * MathHelper.TwoPi;
                float cos = MathF.Cos(theta);
                float sin = MathF.Sin(theta);

                Vector3 localOffset = right * (cos * radiiX[r]) + forward * (sin * radiiZ[r]);
                Vector3 pos = joints[r] + localOffset;
                Vector3 norm = localOffset.LengthSquared() > 1e-6f ? Vector3.Normalize(localOffset) : tangent;
                verts[r * stride + s] = new VertexPositionNormalTexture(pos, norm, new Vector2(u, (float)r / (rings - 1)));
            }
        }

        // Solid rounded end-cap centers so limbs and hair are never hollow
        Vector3 startDir = Vector3.Normalize(joints[0] - joints[1]);
        Vector3 endDir = Vector3.Normalize(joints[rings - 1] - joints[rings - 2]);
        short startCapIdx = (short)(rings * stride);
        short endCapIdx = (short)(rings * stride + 1);
        verts[startCapIdx] = new VertexPositionNormalTexture(joints[0] + startDir * (radiiX[0] * 0.65f), startDir, new Vector2(0.5f, 0f));
        verts[endCapIdx] = new VertexPositionNormalTexture(joints[rings - 1] + endDir * (radiiX[rings - 1] * 0.65f), endDir, new Vector2(0.5f, 1f));

        int idx = 0;
        for (int r = 0; r < rings - 1; r++)
        {
            for (int s = 0; s < slices; s++)
            {
                short a = (short)(r * stride + s);
                short b = (short)((r + 1) * stride + s);
                short c = (short)((r + 1) * stride + (s + 1));
                short d = (short)(r * stride + (s + 1));
                indices[idx++] = a; indices[idx++] = b; indices[idx++] = d;
                indices[idx++] = b; indices[idx++] = c; indices[idx++] = d;
            }
        }

        for (int s = 0; s < slices; s++)
        {
            short s0 = (short)s;
            short s1 = (short)(s + 1);
            indices[idx++] = startCapIdx; indices[idx++] = s1; indices[idx++] = s0;

            short e0 = (short)((rings - 1) * stride + s);
            short e1 = (short)((rings - 1) * stride + s + 1);
            indices[idx++] = endCapIdx; indices[idx++] = e0; indices[idx++] = e1;
        }

        ApplyMaterial(mat, emissive);
        _worldEffect.World = parent;
        _worldEffect.Texture = _whiteTex;
        _worldEffect.DiffuseColor = tint.ToVector3();
        _worldEffect.Alpha = tint.A / 255f;

        foreach (EffectPass pass in _worldEffect.CurrentTechnique.Passes)
        {
            pass.Apply();
            _graphicsDevice.DrawUserIndexedPrimitives(PrimitiveType.TriangleList, verts, 0, verts.Length, indices, 0, indices.Length / 3);
        }
        ApplyMaterial(SurfaceMaterial.Matte);
    }
    private void DrawUnifiedBody3D(
        Matrix root,
        float swing,
        float kneeBendL,
        float kneeBendR,
        Color skinTint,
        Color shirtTint,
        Texture2D outfitTex,
        bool isFemale,
        Vector3? emissive)
    {
        var verts = new List<VertexPositionNormalTexture>(900);
        var indices = new List<short>(3200);

        void AppendWeldedTube(
            Vector3[] centers,
            float[] rx,
            float[] rz,
            float vStart,
            float vEnd,
            float uStart,
            float uEnd,
            int slices,
            bool bustAndGlutes = false,
            bool capTop = false,
            bool capBottom = false,
            float[] ringWidthScale = null)
        {
            int rings = centers.Length;
            int stride = slices + 1;
            int baseVert = verts.Count;
            float uMid = (uStart + uEnd) * 0.5f;
            float uHalfSpan = (uEnd - uStart) * 0.5f;

            for (int r = 0; r < rings; r++)
            {
                float tRing = (float)r / (rings - 1);
                float v = MathHelper.Lerp(vStart, vEnd, tRing);
                float wScale = ringWidthScale != null ? ringWidthScale[r] : 1f;
                float rUStart = uMid - uHalfSpan * wScale;
                float rUEnd = uMid + uHalfSpan * wScale;
                Vector3 c = centers[r];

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
                    float u = MathHelper.Lerp(rUStart, rUEnd, uFrac);
                    float theta = (uFrac + 0.25f) * MathHelper.TwoPi;
                    float cos = MathF.Cos(theta);
                    float sin = MathF.Sin(theta);

                    Vector3 offset = right * (cos * rx[r]) + back * (sin * rz[r]);

                    if (bustAndGlutes)
                    {
                        float y = c.Y;
                        if (sin > 0f && y >= 0.73f && y <= 0.87f)
                        {
                            float gluteBand = MathF.Sin((y - 0.73f) / 0.14f * MathHelper.Pi);
                            offset += back * (sin * gluteBand * (0.65f + 0.35f * MathF.Abs(cos)) * (isFemale ? 0.036f : 0.024f));
                        }
                        if (isFemale && sin < -0.15f && y >= 1.05f && y <= 1.21f)
                        {
                            float vBand = MathF.Sin((y - 1.05f) / 0.16f * MathHelper.Pi);
                            float frontFactor = MathF.Pow(-sin, 1.4f);
                            float lobe = MathF.Sin(Math.Clamp(MathF.Abs(cos) * 2.2f, 0.15f, MathHelper.Pi - 0.15f));
                            offset -= back * (vBand * frontFactor * (0.025f + 0.052f * lobe));
                        }
                    }

                    Vector3 pos = c + offset;
                    Vector3 norm = offset.LengthSquared() > 1e-6f ? Vector3.Normalize(offset) : tangent;
                    verts.Add(new VertexPositionNormalTexture(pos, norm, new Vector2(u, v)));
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
                verts.Add(new VertexPositionNormalTexture(centers[0] + topDir * (rx[0] * 0.55f), topDir, new Vector2(uMid, vStart)));
                for (int s = 0; s < slices; s++)
                    indices.AddRange(new short[] { topIdx, (short)(baseVert + s + 1), (short)(baseVert + s) });
            }

            if (capBottom)
            {
                short botIdx = (short)verts.Count;
                int lastR = rings - 1;
                Vector3 botDir = Vector3.Normalize(centers[lastR] - centers[lastR - 1]);
                verts.Add(new VertexPositionNormalTexture(centers[lastR] + botDir * (rx[lastR] * 0.55f), botDir, new Vector2(uMid, vEnd)));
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
        var torsoWidthScale = new float[ys.Length];
        float maxTorsoPerimeter = 0f;
        for (int i = 0; i < ys.Length; i++)
        {
            torsoCenters[i] = new Vector3(0f, ys[i], MathF.Sin((ys[i] - 0.73f) / 0.69f * MathHelper.Pi) * -0.015f);
            float perim = MathF.PI * (rx[i] + rz[i]);
            if (isFemale && ys[i] >= 1.05f && ys[i] <= 1.21f) perim += 0.065f;
            if (ys[i] >= 0.73f && ys[i] <= 0.87f) perim += isFemale ? 0.045f : 0.030f;
            torsoWidthScale[i] = perim;
            if (perim > maxTorsoPerimeter) maxTorsoPerimeter = perim;
        }
        for (int i = 0; i < ys.Length; i++)
            torsoWidthScale[i] /= maxTorsoPerimeter;

        AppendWeldedTube(torsoCenters, rx, rz, 0.00f, 0.57f, 0.00f, 0.50f, slices: 26, bustAndGlutes: true, capBottom: true, ringWidthScale: torsoWidthScale);

        float hipSpread = isFemale ? 0.088f : 0.094f;
        float hipR = isFemale ? 0.078f : 0.080f;
        float kneeR = isFemale ? 0.058f : 0.062f;
        float ankleR = isFemale ? 0.043f : 0.047f;
        float[] legWidthScale = { 1.0f, 0.92f, 0.76f, 0.68f, 0.58f, 0.78f };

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

            AppendWeldedTube(
                new[]
                {
                    hipPivot + Vector3.Transform(new Vector3(0f, 0.03f, 0f), hipRot),
                    hipPivot + Vector3.Transform(new Vector3(0f, -0.16f, 0f), hipRot),
                    hipPivot + kneeRel,
                    hipPivot + Vector3.Lerp(kneeRel, ankleRel, 0.55f),
                    hipPivot + ankleRel,
                    hipPivot + footRel
                },
                new[] { hipR * 0.96f, hipR * 0.88f, kneeR, kneeR * 0.88f, ankleR, ankleR * 1.15f },
                new[] { hipR * 1.02f, hipR * 0.92f, kneeR * 1.04f, kneeR * 0.92f, ankleR * 1.05f, ankleR * 1.85f },
                0.57f, 1.00f, 0.50f, 0.72f, slices: 18, capTop: true, capBottom: true, ringWidthScale: legWidthScale
            );
        }

        float shoulderX = isFemale ? 0.148f : 0.180f;
        float armR = isFemale ? 0.046f : 0.056f;
        float[] armWidthScale = { 1.0f, 0.85f, 0.72f, 0.62f, 0.52f, 0.55f };

        for (int side = -1; side <= 1; side += 2)
        {
            float armSwing = side == -1 ? -swing * 0.70f : swing * 0.70f;
            Vector3 shoulderPivot = new(side * shoulderX, 1.20f, 0f);
            Matrix armRot = Matrix.CreateRotationZ(side * 0.07f) * Matrix.CreateRotationX(armSwing);

            Vector3 p0 = shoulderPivot + Vector3.Transform(new Vector3(-side * 0.045f, 0.01f, 0f), armRot);
            Vector3 p1 = shoulderPivot + Vector3.Transform(new Vector3(0f, -0.08f, 0f), armRot);
            Vector3 p2 = shoulderPivot + Vector3.Transform(new Vector3(0f, -0.23f, 0.01f), armRot);
            Vector3 p3 = shoulderPivot + Vector3.Transform(new Vector3(0f, -0.35f, -0.02f), armRot);
            Vector3 p4 = shoulderPivot + Vector3.Transform(new Vector3(0f, -0.45f, -0.048f), armRot);
            Vector3 p5 = shoulderPivot + Vector3.Transform(new Vector3(0f, -0.50f, -0.056f), armRot);

            AppendWeldedTube(
                new[] { p0, p1, p2, p3, p4, p5 },
                new[] { armR * 1.15f, armR * 0.96f, armR * 0.80f, armR * 0.68f, armR * 0.55f, armR * 0.62f },
                new[] { armR * 1.20f, armR * 0.98f, armR * 0.82f, armR * 0.70f, armR * 0.58f, armR * 0.48f },
                0.14f, 0.54f, 0.74f, 1.00f, slices: 16, capTop: true, capBottom: true, ringWidthScale: armWidthScale
            );
        }

        var vArr = verts.ToArray();
        var iArr = indices.ToArray();

        ApplyMaterial(SurfaceMaterial.Satin, emissive);
        _worldEffect.World = root;
        _worldEffect.Texture = _whiteTex;
        _worldEffect.DiffuseColor = skinTint.ToVector3();
        _worldEffect.Alpha = 1f;

        foreach (EffectPass pass in _worldEffect.CurrentTechnique.Passes)
        {
            pass.Apply();
            _graphicsDevice.DrawUserIndexedPrimitives(PrimitiveType.TriangleList, vArr, 0, vArr.Length, iArr, 0, iArr.Length / 3);
        }

        _graphicsDevice.BlendState = BlendState.AlphaBlend;
        _graphicsDevice.DepthStencilState = DepthStencilState.DepthRead;
        ApplyMaterial(SurfaceMaterial.Matte, emissive);
        _worldEffect.Texture = outfitTex;
        _worldEffect.DiffuseColor = shirtTint.ToVector3();
        _worldEffect.Alpha = 1f;

        foreach (EffectPass pass in _worldEffect.CurrentTechnique.Passes)
        {
            pass.Apply();
            _graphicsDevice.DrawUserIndexedPrimitives(PrimitiveType.TriangleList, vArr, 0, vArr.Length, iArr, 0, iArr.Length / 3);
        }

        _graphicsDevice.DepthStencilState = DepthStencilState.Default;
        ApplyMaterial(SurfaceMaterial.Matte);
    }
    public void DrawCharacter3D(
        Vector3 position,
        float facingYaw,
        float walkCycle,
        Color coatColor,
        Color hairColor,
        bool isFed,
        bool wearHat,
        bool isFemale = false,
        Color? tintOverride = null,
        float scale = 1f)
    {
        Color Tint(Color c) => tintOverride.HasValue ? Color.Lerp(c, tintOverride.Value, 0.55f) : c;
        Vector3? glow = tintOverride.HasValue ? tintOverride.Value.ToVector3() * 0.35f : null;

        Matrix root = Matrix.CreateScale(scale) * Matrix.CreateRotationY(facingYaw) * Matrix.CreateTranslation(position);
        float swing = MathF.Sin(walkCycle) * 0.48f;
        float kneeBendL = MathF.Max(0f, -MathF.Sin(walkCycle)) * 0.45f;
        float kneeBendR = MathF.Max(0f, MathF.Sin(walkCycle)) * 0.45f;
        float bob = MathF.Abs(MathF.Sin(walkCycle)) * 0.025f;

        Color skin = Tint(new Color(238, 196, 165));
        Color coat = Tint(isFed ? Color.White : coatColor);
        Color hair = Tint(isFed ? new Color(20, 20, 24) : hairColor);

        RegisteredOutfit outfit = ClothingTextureGenerator.ResolveOutfit(_graphicsDevice, isFed, isPlayer: wearHat, isFemale, coatColor);
        Color effectiveTint = outfit.AllowColorTint ? coat : Tint(Color.White);
        Matrix bodyRoot = Matrix.CreateTranslation(0f, bob, 0f) * root;

        DrawUnifiedBody3D(bodyRoot, swing, kneeBendL, kneeBendR, skin, effectiveTint, outfit.Texture, isFemale, glow);

        float hipSpread = isFemale ? 0.088f : 0.094f;
        for (int side = -1; side <= 1; side += 2)
        {
            float legSwing = side == -1 ? swing : -swing;
            float kneeBend = side == -1 ? kneeBendL : kneeBendR;
            Matrix hipRot = Matrix.CreateRotationX(legSwing) * Matrix.CreateTranslation(side * hipSpread, 0.74f, 0.005f) * bodyRoot;
            Vector3 kneePos = new(0f, -0.33f, 0f);
            Matrix kneeRot = Matrix.CreateRotationX(-kneeBend) * Matrix.CreateTranslation(kneePos) * hipRot;
            DrawSphere3D(Matrix.CreateScale(0.105f, 0.072f, 0.21f) * Matrix.CreateTranslation(0f, -0.382f, -0.045f) * kneeRot, Tint(new Color(38, 34, 34)), SurfaceMaterial.Satin, glow);

            float armSwing = side == -1 ? -swing * 0.70f : swing * 0.70f;
            Matrix armRot = Matrix.CreateRotationZ(side * 0.07f) * Matrix.CreateRotationX(armSwing) * Matrix.CreateTranslation(side * (isFemale ? 0.148f : 0.180f), 1.20f, 0f) * bodyRoot;
            DrawSphere3D(Matrix.CreateScale(0.058f, 0.088f, 0.045f) * Matrix.CreateTranslation(0f, -0.495f, -0.056f) * armRot, skin, SurfaceMaterial.Satin, glow);
        }

        float headW = isFemale ? 0.205f : 0.220f;
        float headH = 0.265f;
        float headD = 0.222f;
        Vector3 headCenter = new(0f, 1.485f, -0.012f);

        DrawSphere3D(Matrix.CreateScale(headW, headH, headD) * Matrix.CreateTranslation(headCenter) * bodyRoot, skin, SurfaceMaterial.Satin, glow);
        DrawSphere3D(Matrix.CreateScale(0.024f, 0.040f, 0.034f) * Matrix.CreateTranslation(0f, 1.478f, -0.120f) * bodyRoot, skin, SurfaceMaterial.Satin, glow);

        if (isFed)
        {
            DrawSphere3D(Matrix.CreateScale(0.078f, 0.040f, 0.03f) * Matrix.CreateTranslation(-0.045f, 1.500f, -0.106f) * bodyRoot, Color.Black, SurfaceMaterial.Metal);
            DrawSphere3D(Matrix.CreateScale(0.078f, 0.040f, 0.03f) * Matrix.CreateTranslation(0.045f, 1.500f, -0.106f) * bodyRoot, Color.Black, SurfaceMaterial.Metal);
            DrawBox3D(Matrix.CreateScale(0.18f, 0.014f, 0.025f) * Matrix.CreateTranslation(0f, 1.507f, -0.104f) * bodyRoot, Color.Black, material: SurfaceMaterial.Metal);
        }
        else
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float ex = side * 0.044f;
                DrawSphere3D(Matrix.CreateScale(0.032f, 0.026f, 0.018f) * Matrix.CreateTranslation(ex, 1.500f, -0.106f) * bodyRoot, Color.White, SurfaceMaterial.Satin);
                DrawSphere3D(Matrix.CreateScale(0.019f, 0.020f, 0.016f) * Matrix.CreateTranslation(ex, 1.500f, -0.112f) * bodyRoot, new Color(36, 48, 68), SurfaceMaterial.Satin);
                DrawCapsule3D(
                    new Vector3(ex - side * 0.016f, 1.524f, -0.104f),
                    new Vector3(ex + side * 0.018f, 1.521f, -0.100f),
                    0.0045f, 0.0045f, bodyRoot, hair, SurfaceMaterial.Matte
                );
            }

            Color lipColor = Tint(new Color(195, 118, 112));
            DrawCapsule3D(new Vector3(-0.022f, 1.436f, -0.104f), new Vector3(0f, 1.431f, -0.110f), 0.0042f, 0.0042f, bodyRoot, lipColor, SurfaceMaterial.Satin);
            DrawCapsule3D(new Vector3(0f, 1.431f, -0.110f), new Vector3(0.022f, 1.436f, -0.104f), 0.0042f, 0.0042f, bodyRoot, lipColor, SurfaceMaterial.Satin);
        }

        DrawSphere3D(Matrix.CreateScale(headW * 1.07f, headH * 0.93f, headD * 1.08f) * Matrix.CreateTranslation(0f, 1.510f, 0.008f) * bodyRoot, hair, SurfaceMaterial.Satin, glow);

        if (isFemale)
        {
            float walkDrift = MathF.Abs(MathF.Sin(walkCycle)) * 0.022f;
            DrawContinuousLimb3D(
                new[]
                {
                    new Vector3(0f, 1.54f, 0.025f),
                    new Vector3(0f, 1.44f, 0.080f),
                    new Vector3(0f, 1.30f, 0.108f + walkDrift * 0.5f),
                    new Vector3(0f, 1.15f, 0.116f + walkDrift),
                    new Vector3(0f, 1.03f, 0.112f + walkDrift * 1.2f)
                },
                new[] { 0.104f, 0.116f, 0.122f, 0.112f, 0.084f },
                new[] { 0.092f, 0.075f, 0.056f, 0.044f, 0.032f },
                bodyRoot,
                hair,
                SurfaceMaterial.Satin,
                glow,
                slices: 24
            );
        }

        if (wearHat)
        {
            Color capColor = Tint(new Color(220, 165, 45));
            DrawSphere3D(Matrix.CreateScale(headW * 1.12f, 0.145f, headD * 1.12f) * Matrix.CreateTranslation(0f, 1.550f, 0.002f) * bodyRoot, capColor, SurfaceMaterial.Matte, glow);
            DrawSphere3D(Matrix.CreateScale(0.19f, 0.024f, 0.18f) * Matrix.CreateRotationX(0.10f) * Matrix.CreateTranslation(0f, 1.523f, -0.135f) * bodyRoot, capColor, SurfaceMaterial.Matte, glow);
        }
    }
    public void DrawFirstPersonCan3D(Camera3D camera, Color canColor, float walkBobPhase)
    {
        float bobX = MathF.Cos(walkBobPhase * 0.5f) * 0.015f;
        float bobY = MathF.Abs(MathF.Sin(walkBobPhase * 0.5f)) * 0.018f;

        Matrix viewOffset =
            Matrix.CreateScale(0.11f, 0.22f, 0.11f) *
            Matrix.CreateRotationZ(0.18f) *
            Matrix.CreateRotationX(-0.15f) *
            Matrix.CreateTranslation(0.24f + bobX, -0.20f - bobY, -0.45f);

        Matrix invView = Matrix.Invert(camera.View);
        Matrix world = viewOffset * invView;

        _graphicsDevice.DepthStencilState = DepthStencilState.None;
        DrawCylinder3D(world, canColor, material: SurfaceMaterial.Metal, emissive: canColor.ToVector3() * 0.15f);
        DrawCylinder3D(Matrix.CreateScale(1.03f, 0.11f, 1.03f) * Matrix.CreateTranslation(0f, 0.52f, 0f) * world, Color.Silver, material: SurfaceMaterial.Metal);
        DrawCylinder3D(Matrix.CreateScale(1.03f, 0.11f, 1.03f) * Matrix.CreateTranslation(0f, -0.52f, 0f) * world, Color.Silver, material: SurfaceMaterial.Metal);
        _graphicsDevice.DepthStencilState = DepthStencilState.Default;
    }

    public void DrawCan3D(Vector3 position, float facingYaw, Color canColor, float scale = 1f)
    {
        Matrix rot = Matrix.CreateRotationY(facingYaw) * Matrix.CreateTranslation(position);
        DrawCylinder3D(Matrix.CreateScale(0.14f * scale, 0.28f * scale, 0.14f * scale) * rot, canColor, material: SurfaceMaterial.Metal, emissive: canColor.ToVector3() * 0.15f);
        DrawCylinder3D(Matrix.CreateScale(0.145f * scale, 0.03f * scale, 0.145f * scale) * Matrix.CreateTranslation(0f, 0.14f * scale, 0f) * rot, Color.Silver, material: SurfaceMaterial.Metal);
        DrawCylinder3D(Matrix.CreateScale(0.145f * scale, 0.03f * scale, 0.145f * scale) * Matrix.CreateTranslation(0f, -0.14f * scale, 0f) * rot, Color.Silver, material: SurfaceMaterial.Metal);
    }

    public void DrawCauldron3D(Vector3 position, float timeSeconds)
    {
        DrawCylinder3D(Matrix.CreateScale(0.65f, 0.10f, 0.65f) * Matrix.CreateTranslation(position + new Vector3(0f, 0.05f, 0f)), Color.OrangeRed, material: SurfaceMaterial.Emissive, emissive: new Vector3(0.85f, 0.25f, 0.05f));
        DrawCylinder3D(Matrix.CreateScale(1.16f, 0.84f, 1.16f) * Matrix.CreateTranslation(position + new Vector3(0f, 0.50f, 0f)), new Color(36, 40, 46), material: SurfaceMaterial.Metal);
        DrawCylinder3D(Matrix.CreateScale(1.30f, 0.14f, 1.30f) * Matrix.CreateTranslation(position + new Vector3(0f, 0.94f, 0f)), new Color(54, 58, 66), material: SurfaceMaterial.Metal);

        float pulse = (MathF.Sin(timeSeconds * 5f) + 1f) * 0.5f;
        Color fizz = Color.Lerp(new Color(50, 235, 95), new Color(150, 255, 130), pulse);
        Vector3 fizzGlow = new Vector3(0.18f, 0.85f, 0.22f) * (0.75f + 0.25f * pulse);
        DrawCylinder3D(Matrix.CreateScale(1.10f, 0.05f, 1.10f) * Matrix.CreateTranslation(position + new Vector3(0f, 1.025f, 0f)), fizz, material: SurfaceMaterial.Emissive, emissive: fizzGlow);

        for (int b = 0; b < 3; b++)
        {
            float cycle = (timeSeconds * 1.1f + b * 0.33f) % 1f;
            float angle = b * 2.1f + timeSeconds * 0.8f;
            float r = 0.22f + b * 0.06f;
            float bx = MathF.Cos(angle) * r;
            float bz = MathF.Sin(angle) * r;
            float by = 1.05f + cycle * 0.55f;
            float bScale = (1f - cycle * 0.6f) * 0.13f;

            DrawBox3D(Matrix.CreateScale(bScale) * Matrix.CreateRotationY(timeSeconds * 2f) * Matrix.CreateTranslation(position + new Vector3(bx, by, bz)), new Color(110, 255, 120), material: SurfaceMaterial.Emissive, emissive: new Vector3(0.2f, 0.9f, 0.25f));
        }

        for (int i = 0; i < 4; i++)
        {
            float a = i * MathHelper.PiOver2 + MathHelper.PiOver4;
            Vector3 footOffset = new(MathF.Cos(a) * 0.44f, 0.10f, MathF.Sin(a) * 0.44f);
            DrawBox3D(Matrix.CreateScale(0.14f, 0.20f, 0.14f) * Matrix.CreateTranslation(position + footOffset), new Color(28, 30, 35), material: SurfaceMaterial.Metal);
        }
    }

    public void DrawCrate3D(Vector3 position, Texture2D crateTex)
    {
        DrawBox3D(Matrix.CreateScale(0.95f, 0.95f, 0.95f) * Matrix.CreateTranslation(position + new Vector3(0f, 0.475f, 0f)), Color.White, crateTex, material: SurfaceMaterial.Matte);
    }

    public void DrawFloor(Texture2D texture, Vector3 center, Vector2 size, Color tint, float tileScale = 1f)
    {
        ApplyMaterial(SurfaceMaterial.Matte);
        float uMax = size.X / tileScale;
        float vMax = size.Y / tileScale;

        _centeredPlaneVertices[0].TextureCoordinate = new Vector2(0f, 0f);
        _centeredPlaneVertices[1].TextureCoordinate = new Vector2(uMax, 0f);
        _centeredPlaneVertices[2].TextureCoordinate = new Vector2(0f, vMax);
        _centeredPlaneVertices[3].TextureCoordinate = new Vector2(uMax, vMax);

        _worldEffect.World = Matrix.CreateScale(size.X, 1f, size.Y) * Matrix.CreateTranslation(center);
        _worldEffect.Texture = texture;
        _worldEffect.DiffuseColor = tint.ToVector3();
        _worldEffect.Alpha = 1f;

        foreach (EffectPass pass in _worldEffect.CurrentTechnique.Passes)
        {
            pass.Apply();
            _graphicsDevice.DrawUserIndexedPrimitives(PrimitiveType.TriangleList, _centeredPlaneVertices, 0, 4, _quadIndices, 0, 2);
        }
    }

    public void DrawWall(Texture2D texture, Vector3 center, Vector2 size, float rotationY, Color tint, float tileScale = 3.2f)
    {
        ApplyMaterial(SurfaceMaterial.Matte);
        float uMax = size.X / tileScale;
        float vMax = size.Y / tileScale;

        _wallVertices[0].TextureCoordinate = new Vector2(0f, 0f);
        _wallVertices[1].TextureCoordinate = new Vector2(uMax, 0f);
        _wallVertices[2].TextureCoordinate = new Vector2(0f, vMax);
        _wallVertices[3].TextureCoordinate = new Vector2(uMax, vMax);

        _worldEffect.World = Matrix.CreateScale(size.X, size.Y, 1f) * Matrix.CreateRotationY(rotationY) * Matrix.CreateTranslation(center);
        _worldEffect.Texture = texture;
        _worldEffect.DiffuseColor = tint.ToVector3();
        _worldEffect.Alpha = 1f;

        foreach (EffectPass pass in _worldEffect.CurrentTechnique.Passes)
        {
            pass.Apply();
            _graphicsDevice.DrawUserIndexedPrimitives(PrimitiveType.TriangleList, _wallVertices, 0, 4, _quadIndices, 0, 2);
        }
    }

    public void DrawBuilding(Texture2D wallTex, Texture2D roofTex, Vector3 center, Vector3 size, Color tint)
    {
        float halfW = size.X * 0.5f;
        float halfD = size.Z * 0.5f;

        DrawWall(wallTex, center + new Vector3(0f, 0f, halfD), new Vector2(size.X, size.Y), 0f, tint);
        DrawWall(wallTex, center + new Vector3(0f, 0f, -halfD), new Vector2(size.X, size.Y), MathHelper.Pi, tint);
        DrawWall(wallTex, center + new Vector3(-halfW, 0f, 0f), new Vector2(size.Z, size.Y), -MathHelper.PiOver2, tint);
        DrawWall(wallTex, center + new Vector3(halfW, 0f, 0f), new Vector2(size.Z, size.Y), MathHelper.PiOver2, tint);

        DrawFloor(roofTex, center + new Vector3(0f, size.Y, 0f), new Vector2(size.X, size.Z), new Color(38, 42, 50), tileScale: size.X);
    }

    public void DrawDoor(Texture2D doorTex, Vector3 wallPos, float rotationY, Color tint, bool isWarehouseDoor = false)
    {
        ApplyMaterial(isWarehouseDoor ? SurfaceMaterial.Metal : SurfaceMaterial.Satin);
        _graphicsDevice.SamplerStates[0] = SamplerState.LinearClamp;
        _wallVertices[0].TextureCoordinate = new Vector2(0f, 0f);
        _wallVertices[1].TextureCoordinate = new Vector2(1f, 0f);
        _wallVertices[2].TextureCoordinate = new Vector2(0f, 1f);
        _wallVertices[3].TextureCoordinate = new Vector2(1f, 1f);

        Vector2 doorSize = isWarehouseDoor ? new Vector2(2.4f, 2.5f) : new Vector2(1.2f, 2.1f);
        _worldEffect.World = Matrix.CreateScale(doorSize.X, doorSize.Y, 1f) * Matrix.CreateRotationY(rotationY) * Matrix.CreateTranslation(wallPos);
        _worldEffect.Texture = doorTex;
        _worldEffect.DiffuseColor = tint.ToVector3();
        _worldEffect.Alpha = 1f;

        foreach (EffectPass pass in _worldEffect.CurrentTechnique.Passes)
        {
            pass.Apply();
            _graphicsDevice.DrawUserIndexedPrimitives(PrimitiveType.TriangleList, _wallVertices, 0, 4, _quadIndices, 0, 2);
        }
        _graphicsDevice.SamplerStates[0] = SamplerState.LinearWrap;
        ApplyMaterial(SurfaceMaterial.Matte);
    }
}
