using System;
using dungeon.Debug;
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

        generator = new DungeonGenerator
        (
            roomCount: 25,
            minRoomSize: 5,
            maxRoomSize: 20,
            roomSpawnRadius: 16
        );
        dungeon = generator.Generate(seed: 0);

        foreach (Room room in dungeon.Rooms)
        {
            Console.WriteLine($"{room.Center}");
        }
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

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Color.DarkSlateBlue);
        DebugColor.SetSeed(0);

        int screenCenterX = graphics.PreferredBackBufferWidth / 2;
        int screenCenterY = graphics.PreferredBackBufferHeight / 2;

        sb.Begin();
        foreach (Room room in dungeon.Rooms)
        {
            Color c = DebugColor.GetRandomColor();
            float centerX = screenCenterX + room.Center.X * TILE_SIZE;
            float centerY = screenCenterY + room.Center.Y * TILE_SIZE;
            float width = room.Dimensions.Width * TILE_SIZE;
            float height = room.Dimensions.Height * TILE_SIZE;

            sb.FillRectangle(
                x: (centerX - width / 2f),
                y: (centerY - height / 2f),
                width: width,
                height: height,
                color: c
            );
            sb.DrawPoint(x: centerX, y: centerY, color: Color.Black, size: 2f * TILE_SIZE);
        }

        sb.DrawCircle(
            x: screenCenterX,
            y: screenCenterY,
            radius: generator.RoomSpawnRadius * TILE_SIZE,
            sides: 32,
            thickness: 3,
            color: Color.GreenYellow
        );

        sb.End();
        base.Draw(gameTime);
    }
}