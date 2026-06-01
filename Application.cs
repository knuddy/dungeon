using System;
using dungeon.Data;
using dungeon.Util;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MonoGame.Extended;

namespace dungeon;

public class Application : Game
{
    private readonly GraphicsDeviceManager graphics;
    private SpriteBatch sb;

    private SpriteFont font;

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
        font = Content.Load<SpriteFont>("font");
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
        Color border,
        bool drawCenter = true
    )
    {
        float x = cX - w / 2f;
        float y = cY - h / 2f;
        sb.FillRectangle(x, y, w, h, color: fill);
        sb.DrawRectangle(x, y, w, h, color: border, thickness: 2f);

        if (drawCenter)
        {
            sb.DrawPoint(cX, cY, color: Color.Black, size: TILE_SIZE);
        }
    }

    private void drawArrowLine(Vector2 start, Vector2 end, Color color, float thickness, float arrowSize)
    {
        sb.DrawLine(start, end, color, thickness);

        // Calculate the angle of the line
        Vector2 direction = end - start;
        float angle = MathF.Atan2(direction.Y, direction.X);


        // Calculate the two backward-facing points for the arrowhead
        // 135 degrees (or 2.356 radians) creates a standard arrow shape pointing at 'end'
        float radians = MathHelper.ToRadians(135);
        Vector2 arrowLeft = end + new Vector2(MathF.Cos(angle + radians) * arrowSize, MathF.Sin(angle + radians) * arrowSize);
        Vector2 arrowRight = end + new Vector2(MathF.Cos(angle - radians) * arrowSize, MathF.Sin(angle - radians) * arrowSize);

        // Draw the arrowhead sides
        sb.DrawLine(end, arrowLeft, color, thickness);
        sb.DrawLine(end, arrowRight, color, thickness);
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Color.DarkSlateBlue);

        Matrix transformMatrix = camera.GetViewMatrix();

        Vector2 screenCenter = new Vector2(graphics.PreferredBackBufferWidth, graphics.PreferredBackBufferHeight) / 2;

        sb.Begin(transformMatrix: transformMatrix);

        // sb.DrawCircle(
        //     x: screenCenter.X,
        //     y: screenCenter.Y,
        //     radius: generator.RoomSpawnRadius * TILE_SIZE,
        //     sides: 32,
        //     thickness: 3,
        //     color: Color.HotPink
        // );

        for (var i = 0; i < dungeon.Rooms.Length; i++)
        {
            RectangleF room = dungeon.Rooms[i];
            Vector2 center = screenCenter + room.Center * TILE_SIZE;
            Vector2 size = room.Size * TILE_SIZE;
            drawRectangle(center.X, center.Y, size.X, size.Y, Color.IndianRed, Color.Black, drawCenter: false);
            sb.DrawString(font, i.ToString(), center - font.MeasureString(i.ToString()) / 2, Color.Black);
        }

        // foreach (RectangleF corridor in dungeon.Corridors)
        // {
        //     Vector2 center = screenCenter + corridor.Center * TILE_SIZE;
        //     Vector2 size = corridor.Size * TILE_SIZE;
        //     drawRectangle(center.X, center.Y, size.X, size.Y, Color.CadetBlue, Color.Black);
        // }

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
            Vector2 a = screenCenter + dungeon.Rooms[edge.A].Center * TILE_SIZE;
            Vector2 b = screenCenter + dungeon.Rooms[edge.B].Center * TILE_SIZE;
            drawArrowLine(a, b, Color.LightPink, 2.5f, 10f);
        }

        void DrawCorridor(RectangleF worldRect, Color color)
        {
            sb.DrawRectangle(
                new RectangleF
                {
                    X = screenCenter.X + worldRect.X * TILE_SIZE,
                    Y = screenCenter.Y + worldRect.Y * TILE_SIZE,
                    Width = worldRect.Width * TILE_SIZE,
                    Height = worldRect.Height * TILE_SIZE
                },
                color: color,
                thickness: 3F
            );
        }

        foreach (Edge edge in dungeon.Mst)
        {
            RectangleF a = dungeon.Rooms[edge.A];
            RectangleF b = dungeon.Rooms[edge.B];

            // Horizontal Overlap (Vertical Corridor)
            if (Collisions.RangesOverlap(a.Left, a.Right, b.Left, b.Right))
            {
                (float overlapStart, float overlapEnd) = Collisions.CalculateRangeOverlap(a.Left, a.Right, b.Left, b.Right);
                float width = MathF.Abs(overlapEnd - overlapStart);

                float top;
                float bottom;

                if (width < DungeonGenerator.MIN_OVERLAP_THRESHOLD)
                {
                    top = a.Y < b.Y ? a.Bottom : b.Top;
                    bottom = a.Y < b.Y ? b.Bottom : a.Top;

                    float targetX;
                    float corridorWidth = a.Width - width;

                    if (a.X < b.X)
                    {
                        // (A) -> (B)
                        targetX = a.X;
                    }
                    else
                    {
                        // (B) <- (A)
                        targetX = a.X + width;
                    }

                    DrawCorridor(new RectangleF(targetX, top, corridorWidth, MathF.Abs(bottom - top)), Color.Goldenrod);
                }
                else
                {
                    top = a.Y < b.Y ? a.Bottom : b.Bottom;
                    bottom = a.Y < b.Y ? b.Top : a.Top;
                    DrawCorridor(new RectangleF(overlapStart, top, width, MathF.Abs(bottom - top)), Color.Goldenrod);
                }
            }
            // Vertical Overlap (Horizontal Corridor)
            else if (Collisions.RangesOverlap(a.Top, a.Bottom, b.Top, b.Bottom))
            {
                (float overlapStart, float overlapEnd) = Collisions.CalculateRangeOverlap(a.Top, a.Bottom, b.Top, b.Bottom);
                float height = MathF.Abs(overlapEnd - overlapStart);

                float left;
                float right;

                if (height < DungeonGenerator.MIN_OVERLAP_THRESHOLD)
                {
                    left = a.X < b.X ? a.Right : b.Left;
                    right = a.X < b.X ? b.Right : a.Left;

                    float targetY;
                    float corridorHeight = a.Height - height;

                    if (a.Y < b.Y)
                    {
                        // (A) is above (B)
                        targetY = a.Y;
                    }
                    else
                    {
                        // (B) is above (A)
                        targetY = a.Y + height;
                    }

                    DrawCorridor(new RectangleF(left, targetY, MathF.Abs(right - left), corridorHeight), Color.LightSeaGreen);
                }
                else
                {
                    left = a.X < b.X ? a.Right : b.Right;
                    right = a.X < b.X ? b.Left : a.Left;
                    DrawCorridor(new RectangleF(left, overlapStart, MathF.Abs(right - left), height), Color.LightSeaGreen);
                }
            }
            // // No Overlap (L-Shaped Corridor)
            else
            {
                if (a.X < b.X)
                {
                    if (a.Y < b.Y)
                    {
                        DrawCorridor(new RectangleF(a.Left, a.Bottom, a.Width, MathF.Abs(b.Bottom - a.Bottom)), Color.LightGray);
                    }
                    else
                    {
                        DrawCorridor(new RectangleF(a.Left, b.Top, a.Width, MathF.Abs(b.Top - a.Top)), Color.LightGray);
                    }

                    DrawCorridor(new RectangleF(a.Right, b.Top, MathF.Abs(b.Left - a.Right), b.Height), Color.LightGray);
                }
                else
                {
                    if (a.Y < b.Y)
                    {
                        DrawCorridor(new RectangleF(a.Left, a.Bottom, a.Width, MathF.Abs(b.Bottom - a.Bottom)), Color.LightGray);
                    }
                    else
                    {
                        DrawCorridor(new RectangleF(a.Left, b.Top, a.Width, MathF.Abs(b.Top - a.Top)), Color.LightGray);
                    }

                    DrawCorridor(new RectangleF(b.Right, b.Top, MathF.Abs(a.Left - b.Right), b.Height), Color.LightGray);
                }
            }
        }

        sb.End();
        base.Draw(gameTime);
    }
}