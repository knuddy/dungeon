using dungeon.Data;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MonoGame.Extended;

namespace dungeon;

public class Application : Game
{
    private readonly GraphicsDeviceManager graphics;
    private SpriteBatch sb;

    private DungeonGenerator generator;
    private Dungeon dungeon;

    private const int TILE_SIZE = 4;

    private OrthographicCamera camera;

    public Application()
    {
        graphics = new GraphicsDeviceManager(this);
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
    }

    protected override void Initialize()
    {
        base.Initialize();
        graphics.PreferredBackBufferWidth = 1920;
        graphics.PreferredBackBufferHeight = 1080;
        graphics.ApplyChanges();

        camera = new OrthographicCamera(GraphicsDevice);

        generator = new DungeonGenerator
        (
            roomCount: 250,
            minRoomWidth: 5,
            maxRoomWidth: 15,
            roomWidthMeanThresholdMultiplier: 1.10f,
            minRoomHeight: 5,
            maxRoomHeight: 15,
            roomHeightMeanThresholdMultiplier: 1.05f,
            roomSpawnRadius: 32
        );
        dungeon = generator.Generate(seed: 0);
    }

    protected override void LoadContent()
    {
        sb = new SpriteBatch(GraphicsDevice);
    }

    protected override void Update(GameTime gameTime)
    {
        if (GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed || Keyboard.GetState().IsKeyDown(Keys.Escape))
            Exit();

        base.Update(gameTime);
    }

    private void drawRectangle(
        float cX,
        float cY,
        float w,
        float h,
        Color fill,
        Color border
    )
    {
        float x = cX - w / 2f;
        float y = cY - h / 2f;
        sb.FillRectangle(x, y, w, h, color: fill);
        sb.DrawRectangle(x, y, w, h, color: border, thickness: 2f);
        sb.DrawPoint(cX, cY, color: Color.Black, size: TILE_SIZE);
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Color.DarkSlateBlue);

        Matrix transformMatrix = camera.GetViewMatrix();

        Vector2 screenCenter = new Vector2(graphics.PreferredBackBufferWidth, graphics.PreferredBackBufferHeight) / 2;

        sb.Begin(transformMatrix: transformMatrix);

        foreach (Room room in dungeon.Rooms)
        {
            Vector2 center = screenCenter + room.Center * TILE_SIZE;
            Vector2 size = room.Dimensions * TILE_SIZE;

            drawRectangle(center.X, center.Y, size.X, size.Y, Color.IndianRed, Color.Black);
        }

        foreach (RectangleF corridor in dungeon.Corridors)
        {
            Vector2 center = screenCenter + corridor.Center * TILE_SIZE;
            Vector2 size = corridor.Size * TILE_SIZE;
            drawRectangle(center.X, center.Y, size.X, size.Y, Color.CadetBlue, Color.Black);
        }

        // foreach (Triangle triangle in dungeon.Triangulation)
        // {
        //     Color lineColour = Color.LightSkyBlue;
        //     Vector2 triAVertexPosition = screenCenter + dungeon.Rooms[triangle.A].Center * TILE_SIZE;
        //     Vector2 triBVertexPosition = screenCenter + dungeon.Rooms[triangle.B].Center * TILE_SIZE;
        //     Vector2 triCVertexPosition = screenCenter + dungeon.Rooms[triangle.C].Center * TILE_SIZE;
        //
        //
        //     sb.DrawLine(triAVertexPosition, triBVertexPosition, lineColour, 1.5f);
        //     sb.DrawLine(triBVertexPosition, triCVertexPosition, lineColour, 1.5f);
        //     sb.DrawLine(triCVertexPosition, triAVertexPosition, lineColour, 1.5f);
        // }

        foreach (Edge edge in dungeon.Mst)
        {
            Vector2 triAVertexPosition = screenCenter + dungeon.Rooms[edge.A].Center * TILE_SIZE;
            Vector2 triBVertexPosition = screenCenter + dungeon.Rooms[edge.B].Center * TILE_SIZE;
            sb.DrawLine(triAVertexPosition, triBVertexPosition, Color.LightGray, 4.5f);
        }

        sb.DrawCircle(
            x: screenCenter.X,
            y: screenCenter.Y,
            radius: generator.RoomSpawnRadius * TILE_SIZE,
            sides: 32,
            thickness: 5,
            color: Color.HotPink
        );

        sb.End();
        base.Draw(gameTime);
    }
}