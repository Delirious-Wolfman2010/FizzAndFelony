using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace YourProjectName.Core;

public class Renderer3D
{
    private readonly GraphicsDevice _graphicsDevice;
    private readonly BasicEffect _worldEffect;
    private readonly AlphaTestEffect _billboardEffect;
    private readonly VertexPositionNormalTexture[] _wallVertices;
    private readonly VertexPositionNormalTexture[] _centeredPlaneVertices;
    private readonly short[] _quadIndices = { 0, 1, 2, 2, 1, 3 };

    public Renderer3D(GraphicsDevice graphicsDevice)
    {
        _graphicsDevice = graphicsDevice;

        _worldEffect = new BasicEffect(graphicsDevice)
        {
            TextureEnabled = true,
            LightingEnabled = true
        };
        _worldEffect.EnableDefaultLighting();
        _worldEffect.AmbientLightColor = new Vector3(0.55f, 0.58f, 0.65f);

        _billboardEffect = new AlphaTestEffect(graphicsDevice)
        {
            AlphaFunction = CompareFunction.Greater,
            ReferenceAlpha = 128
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
    }

    public void Begin(Camera3D camera)
    {
        _graphicsDevice.DepthStencilState = DepthStencilState.Default;
        _graphicsDevice.BlendState = BlendState.AlphaBlend;
        _graphicsDevice.RasterizerState = RasterizerState.CullNone;
        _graphicsDevice.SamplerStates[0] = SamplerState.LinearWrap;

        _worldEffect.View = camera.View;
        _worldEffect.Projection = camera.Projection;

        _billboardEffect.View = camera.View;
        _billboardEffect.Projection = camera.Projection;
    }

    public void DrawBillboard(
        Texture2D texture,
        Vector3 worldPos,
        Vector2 size,
        Color tint,
        Camera3D camera,
        Rectangle? sourceRect = null,
        bool flipHorizontal = false)
    {
        _graphicsDevice.SamplerStates[0] = SamplerState.LinearClamp;

        float u0 = 0f, v0 = 0f, u1 = 1f, v1 = 1f;

        if (sourceRect.HasValue)
        {
            Rectangle r = sourceRect.Value;
            u0 = (float)r.X / texture.Width;
            v0 = (float)r.Y / texture.Height;
            u1 = (float)(r.X + r.Width) / texture.Width;
            v1 = (float)(r.Y + r.Height) / texture.Height;
        }

        if (!flipHorizontal)
            (u0, u1) = (u1, u0);

        _wallVertices[0].TextureCoordinate = new Vector2(u0, v0);
        _wallVertices[1].TextureCoordinate = new Vector2(u1, v0);
        _wallVertices[2].TextureCoordinate = new Vector2(u0, v1);
        _wallVertices[3].TextureCoordinate = new Vector2(u1, v1);

        Matrix billboard = Matrix.CreateConstrainedBillboard(
            worldPos,
            camera.Position,
            Vector3.Up,
            null,
            null
        );

        _billboardEffect.World = Matrix.CreateScale(size.X, size.Y, 1f) * billboard;
        _billboardEffect.Texture = texture;
        _billboardEffect.DiffuseColor = tint.ToVector3();
        _billboardEffect.Alpha = tint.A / 255f;

        foreach (EffectPass pass in _billboardEffect.CurrentTechnique.Passes)
        {
            pass.Apply();
            _graphicsDevice.DrawUserIndexedPrimitives(
                PrimitiveType.TriangleList,
                _wallVertices, 0, 4,
                _quadIndices, 0, 2
            );
        }

        _graphicsDevice.SamplerStates[0] = SamplerState.LinearWrap;
    }
    public void DrawFloor(Texture2D texture, Vector3 center, Vector2 size, Color tint, float tileScale = 1f)
    {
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
            _graphicsDevice.DrawUserIndexedPrimitives(
                PrimitiveType.TriangleList,
                _centeredPlaneVertices, 0, 4,
                _quadIndices, 0, 2
            );
        }
    }

    public void DrawWall(Texture2D texture, Vector3 center, Vector2 size, float rotationY, Color tint, float tileScale = 3.2f)
    {
        float uMax = size.X / tileScale;
        float vMax = size.Y / tileScale;

        _wallVertices[0].TextureCoordinate = new Vector2(0f, 0f);
        _wallVertices[1].TextureCoordinate = new Vector2(uMax, 0f);
        _wallVertices[2].TextureCoordinate = new Vector2(0f, vMax);
        _wallVertices[3].TextureCoordinate = new Vector2(uMax, vMax);

        Matrix world = Matrix.CreateScale(size.X, size.Y, 1f) *
                       Matrix.CreateRotationY(rotationY) *
                       Matrix.CreateTranslation(center);

        _worldEffect.World = world;
        _worldEffect.Texture = texture;
        _worldEffect.DiffuseColor = tint.ToVector3();
        _worldEffect.Alpha = 1f;

        foreach (EffectPass pass in _worldEffect.CurrentTechnique.Passes)
        {
            pass.Apply();
            _graphicsDevice.DrawUserIndexedPrimitives(
                PrimitiveType.TriangleList,
                _wallVertices, 0, 4,
                _quadIndices, 0, 2
            );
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
        _graphicsDevice.SamplerStates[0] = SamplerState.LinearClamp;
        _wallVertices[0].TextureCoordinate = new Vector2(0f, 0f);
        _wallVertices[1].TextureCoordinate = new Vector2(1f, 0f);
        _wallVertices[2].TextureCoordinate = new Vector2(0f, 1f);
        _wallVertices[3].TextureCoordinate = new Vector2(1f, 1f);

        Vector2 doorSize = isWarehouseDoor ? new Vector2(2.4f, 2.5f) : new Vector2(1.2f, 2.1f);
        Matrix world = Matrix.CreateScale(doorSize.X, doorSize.Y, 1f) *
                       Matrix.CreateRotationY(rotationY) *
                       Matrix.CreateTranslation(wallPos);

        _worldEffect.World = world;
        _worldEffect.Texture = doorTex;
        _worldEffect.DiffuseColor = tint.ToVector3();
        _worldEffect.Alpha = 1f;

        foreach (EffectPass pass in _worldEffect.CurrentTechnique.Passes)
        {
            pass.Apply();
            _graphicsDevice.DrawUserIndexedPrimitives(
                PrimitiveType.TriangleList,
                _wallVertices, 0, 4,
                _quadIndices, 0, 2
            );
        }
        _graphicsDevice.SamplerStates[0] = SamplerState.LinearWrap;
    }
}
