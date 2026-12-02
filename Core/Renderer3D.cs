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
                // Premultiplied alpha so transparent pixels are (0,0,0,0) instead of adding white!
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

        // Smooth spherical cloud sky dome (no box corner seams!)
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

        // Round 3D Sun & Moon orbiting across the sky
        float sunAngle = (timeOfDay - 0.20f) * MathHelper.TwoPi;
        Vector3 sunOffset = new Vector3(MathF.Cos(sunAngle) * 65f, MathF.Sin(sunAngle) * 42f + 16f, -55f);
        Vector3 moonOffset = new Vector3(-MathF.Cos(sunAngle) * 65f, -MathF.Sin(sunAngle) * 42f + 16f, -55f);

        _skyEffect.Texture = _whiteTex;

        if (sunOffset.Y > 2f)
        {
            // Soft outer solar glow + bright round sun sphere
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

    public void DrawCharacter3D(
        Vector3 position,
        float facingYaw,
        float walkCycle,
        Color coatColor,
        Color hairColor,
        bool isFed,
        bool wearHat,
        Color? tintOverride = null,
        float scale = 1f)
    {
        Color Tint(Color c) => tintOverride.HasValue ? Color.Lerp(c, tintOverride.Value, 0.55f) : c;
        Vector3? glow = tintOverride.HasValue ? tintOverride.Value.ToVector3() * 0.35f : null;

        Matrix root = Matrix.CreateRotationY(facingYaw) * Matrix.CreateTranslation(position);
        float swing = MathF.Sin(walkCycle) * 0.55f;
        float bob = MathF.Abs(MathF.Sin(walkCycle)) * 0.04f;

        Color skin = Tint(new Color(235, 195, 160));
        Color pants = Tint(isFed ? new Color(22, 25, 32) : new Color(48, 54, 68));
        Color coat = Tint(isFed ? new Color(26, 30, 38) : coatColor);
        Color hair = Tint(isFed ? new Color(20, 20, 24) : hairColor);

        Matrix leftLeg = Matrix.CreateTranslation(0f, -0.31f, 0f) * Matrix.CreateRotationX(swing) * Matrix.CreateTranslation(-0.12f, 0.62f, 0f) * root;
        Matrix rightLeg = Matrix.CreateTranslation(0f, -0.31f, 0f) * Matrix.CreateRotationX(-swing) * Matrix.CreateTranslation(0.12f, 0.62f, 0f) * root;
        DrawBox3D(Matrix.CreateScale(0.18f, 0.62f, 0.20f) * leftLeg, pants, material: SurfaceMaterial.Matte, emissive: glow);
        DrawBox3D(Matrix.CreateScale(0.18f, 0.62f, 0.20f) * rightLeg, pants, material: SurfaceMaterial.Matte, emissive: glow);

        Matrix torso = Matrix.CreateTranslation(0f, 0.94f + bob, 0f) * root;
        DrawBox3D(Matrix.CreateScale(0.46f, 0.64f, 0.26f) * torso, coat, material: SurfaceMaterial.Matte, emissive: glow);

        if (isFed)
        {
            DrawBox3D(Matrix.CreateScale(0.14f, 0.34f, 0.03f) * Matrix.CreateTranslation(0f, 1.06f + bob, -0.135f) * root, Tint(Color.WhiteSmoke), material: SurfaceMaterial.Matte);
            DrawBox3D(Matrix.CreateScale(0.05f, 0.28f, 0.04f) * Matrix.CreateTranslation(0f, 1.03f + bob, -0.14f) * root, Tint(Color.Crimson), material: SurfaceMaterial.Satin);
        }

        Matrix leftArm = Matrix.CreateTranslation(0f, -0.27f, 0f) * Matrix.CreateRotationX(-swing * 0.8f) * Matrix.CreateTranslation(-0.32f, 1.22f + bob, 0f) * root;
        Matrix rightArm = Matrix.CreateTranslation(0f, -0.27f, 0f) * Matrix.CreateRotationX(swing * 0.8f) * Matrix.CreateTranslation(0.32f, 1.22f + bob, 0f) * root;
        DrawBox3D(Matrix.CreateScale(0.15f, 0.54f, 0.16f) * leftArm, coat, material: SurfaceMaterial.Matte, emissive: glow);
        DrawBox3D(Matrix.CreateScale(0.15f, 0.54f, 0.16f) * rightArm, coat, material: SurfaceMaterial.Matte, emissive: glow);

        Matrix head = Matrix.CreateTranslation(0f, 1.46f + bob, 0f) * root;
        DrawBox3D(Matrix.CreateScale(0.36f, 0.36f, 0.36f) * head, skin, material: SurfaceMaterial.Satin, emissive: glow);

        if (isFed)
        {
            DrawBox3D(Matrix.CreateScale(0.30f, 0.08f, 0.04f) * Matrix.CreateTranslation(0f, 1.48f + bob, -0.185f) * root, Color.Black, material: SurfaceMaterial.Metal);
        }
        else
        {
            DrawBox3D(Matrix.CreateScale(0.05f, 0.05f, 0.03f) * Matrix.CreateTranslation(-0.08f, 1.48f + bob, -0.185f) * root, new Color(25, 25, 30));
            DrawBox3D(Matrix.CreateScale(0.05f, 0.05f, 0.03f) * Matrix.CreateTranslation(0.08f, 1.48f + bob, -0.185f) * root, new Color(25, 25, 30));
        }

        DrawBox3D(Matrix.CreateScale(0.38f, 0.12f, 0.38f) * Matrix.CreateTranslation(0f, 1.62f + bob, 0f) * root, hair, material: SurfaceMaterial.Matte, emissive: glow);
        if (wearHat)
        {
            Color capColor = Tint(new Color(220, 165, 45));
            DrawBox3D(Matrix.CreateScale(0.39f, 0.13f, 0.39f) * Matrix.CreateTranslation(0f, 1.64f + bob, 0f) * root, capColor, material: SurfaceMaterial.Matte, emissive: glow);
            DrawBox3D(Matrix.CreateScale(0.34f, 0.04f, 0.22f) * Matrix.CreateTranslation(0f, 1.59f + bob, -0.24f) * root, capColor, material: SurfaceMaterial.Matte, emissive: glow);
        }
    }
    public void DrawFirstPersonCan3D(Camera3D camera, Color canColor, float walkBobPhase)
    {
        float bobX = MathF.Cos(walkBobPhase * 0.5f) * 0.015f;
        float bobY = MathF.Abs(MathF.Sin(walkBobPhase * 0.5f)) * 0.018f;

        // Place can in view-space (lower right in front of camera) and transform to world space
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
