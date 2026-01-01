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

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Color.DarkSlateBlue);

        Matrix transformMatrix = camera.GetViewMatrix();

        Vector2 screenCenter = new Vector2(graphics.PreferredBackBufferWidth, graphics.PreferredBackBufferHeight) / 2;

        sb.Begin(transformMatrix: transformMatrix);

        sb.DrawCircle(
            x: screenCenter.X,
            y: screenCenter.Y,
            radius: generator.RoomSpawnRadius * TILE_SIZE,
            sides: 32,
            thickness: 3,
            color: Color.HotPink
        );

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
            RectangleF a = dungeon.Rooms[edge.A];
            RectangleF b = dungeon.Rooms[edge.B];

            if (Collisions.RangesOverlap(a.Left, a.Right, b.Left, b.Right))
            {
                (float overlapStart, float overlapEnd) = Collisions.CalculateRangeOverlap(a.Left, a.Right, b.Left, b.Right);
                float top = a.Y < b.Y ? a.Bottom : b.Bottom;
                float bottom = a.Y < b.Y ? b.Top : a.Top;

                var overlapRectangle = new RectangleF
                {
                    X = overlapStart,
                    Y = top,
                    Width = MathF.Abs(overlapEnd - overlapStart),
                    Height = MathF.Abs(bottom - top)
                };

                if (MathF.Abs(overlapEnd - overlapStart) < DungeonGenerator.MIN_OVERLAP_THRESHOLD)
                {
                    top = a.Y < b.Y ? a.Top : b.Top;
                    bottom = a.Y < b.Y ? b.Top : a.Top;
                    overlapRectangle = new RectangleF
                    {
                        X = a.X,
                        Y = top,
                        Width = a.Width - overlapRectangle.Width,
                        Height = MathF.Abs(bottom - top)
                    };
                }


                sb.DrawRectangle(
                    new RectangleF
                    {
                        X = screenCenter.X + overlapRectangle.X * TILE_SIZE,
                        Y = screenCenter.Y + overlapRectangle.Y * TILE_SIZE,
                        Width = overlapRectangle.Width * TILE_SIZE,
                        Height = overlapRectangle.Height * TILE_SIZE
                    },
                    color: Color.Goldenrod,
                    thickness: 3F
                );
            }
            else if (Collisions.RangesOverlap(a.Top, a.Bottom, b.Top, b.Bottom))
            {
                (float overlapStart, float overlapEnd) = Collisions.CalculateRangeOverlap(a.Top, a.Bottom, b.Top, b.Bottom);

                float left = a.X < b.X ? a.Right : b.Right;
                float right = a.X < b.X ? b.Left : a.Left;
                var overlapRectangle = new RectangleF
                {
                    X = screenCenter.X + left * TILE_SIZE,
                    Y = screenCenter.Y + overlapStart * TILE_SIZE,
                    Width = MathF.Abs(right - left) * TILE_SIZE,
                    Height = MathF.Abs(overlapEnd - overlapStart) * TILE_SIZE
                };

                sb.DrawRectangle(overlapRectangle, color: Color.LightSeaGreen, thickness: 3F);
            }
            else
            {
                if (a.X < b.X)
                {
                    if (a.Y < b.Y)
                    {
                        var overlapRectangleOne = new RectangleF
                        {
                            X = screenCenter.X + a.Left * TILE_SIZE,
                            Y = screenCenter.Y + a.Bottom * TILE_SIZE,
                            Width = a.Width * TILE_SIZE,
                            Height = MathF.Abs(b.Bottom - a.Bottom) * TILE_SIZE
                        };

                        sb.DrawRectangle(overlapRectangleOne, color: Color.LightGray, thickness: 3F);

                        var overlapRectangleTwo = new RectangleF
                        {
                            X = screenCenter.X + a.Right * TILE_SIZE,
                            Y = screenCenter.Y + b.Top * TILE_SIZE,
                            Width = MathF.Abs(b.Left - a.Right) * TILE_SIZE,
                            Height = b.Height * TILE_SIZE
                        };

                        sb.DrawRectangle(overlapRectangleTwo, color: Color.LightGray, thickness: 3F);
                    }
                    else
                    {
                        var overlapRectangleOne = new RectangleF
                        {
                            X = screenCenter.X + a.Left * TILE_SIZE,
                            Y = screenCenter.Y + b.Top * TILE_SIZE,
                            Width = a.Width * TILE_SIZE,
                            Height = MathF.Abs(b.Top - a.Top) * TILE_SIZE
                        };

                        sb.DrawRectangle(overlapRectangleOne, color: Color.LightGray, thickness: 3F);

                        var overlapRectangleTwo = new RectangleF
                        {
                            X = screenCenter.X + a.Right * TILE_SIZE,
                            Y = screenCenter.Y + b.Top * TILE_SIZE,
                            Width = MathF.Abs(b.Left - a.Right) * TILE_SIZE,
                            Height = b.Height * TILE_SIZE
                        };

                        sb.DrawRectangle(overlapRectangleTwo, color: Color.LightGray, thickness: 3F);
                    }
                }
                else
                {
                    if (a.Y < b.Y)
                    {
                        var overlapRectangleOne = new RectangleF
                        {
                            X = screenCenter.X + a.Left * TILE_SIZE,
                            Y = screenCenter.Y + a.Bottom * TILE_SIZE,
                            Width = a.Width * TILE_SIZE,
                            Height = MathF.Abs(b.Bottom - a.Bottom) * TILE_SIZE
                        };

                        sb.DrawRectangle(overlapRectangleOne, color: Color.LightGray, thickness: 3F);

                        var overlapRectangleTwo = new RectangleF
                        {
                            X = screenCenter.X + b.Right * TILE_SIZE,
                            Y = screenCenter.Y + b.Top * TILE_SIZE,
                            Width = MathF.Abs(a.Left - b.Right) * TILE_SIZE,
                            Height = b.Height * TILE_SIZE
                        };

                        sb.DrawRectangle(overlapRectangleTwo, color: Color.LightGray, thickness: 3F);
                    }
                    else
                    {
                        var overlapRectangleOne = new RectangleF
                        {
                            X = screenCenter.X + a.Left * TILE_SIZE,
                            Y = screenCenter.Y + b.Top * TILE_SIZE,
                            Width = a.Width * TILE_SIZE,
                            Height = MathF.Abs(b.Top - a.Top) * TILE_SIZE
                        };

                        sb.DrawRectangle(overlapRectangleOne, color: Color.LightGray, thickness: 3F);

                        var overlapRectangleTwo = new RectangleF
                        {
                            X = screenCenter.X + b.Right * TILE_SIZE,
                            Y = screenCenter.Y + b.Top * TILE_SIZE,
                            Width = MathF.Abs(a.Left - b.Right) * TILE_SIZE,
                            Height = b.Height * TILE_SIZE
                        };

                        sb.DrawRectangle(overlapRectangleTwo, color: Color.LightGray, thickness: 3F);
                    }
                }
            }
        }

        sb.End();
        base.Draw(gameTime);
    }
}