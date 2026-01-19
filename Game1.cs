using System;
using System.Collections.Generic;
using System.IO; 
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Audio;

namespace ZombieInvasion
{
    public enum GameState { Menu, Playing, Settings, Credits, GameOver }
    public enum Difficulty { Easy, Normal, Hard }

    public class Game1 : Game
    {
        GraphicsDeviceManager graphics;
        SpriteBatch spriteBatch;

        GameState currentState = GameState.Menu; 
        Difficulty currentDifficulty = Difficulty.Normal; 

        SoundEffect sfxShoot, sfxZombieDie, sfxPowerUp, sfxMega, menuMusic;
        SoundEffectInstance menuMusicInstance;
        bool isMusicOn = true; 

        Texture2D pixel, playerTexture, zombieTexture, bulletTexture, powerupTexture;
        SpriteFont gameFont; 

        Vector2 playerPosition; 
        float playerRotation;
        int playerHealth = 100; 
        int playerMaxHealth = 100;

        int score = 0;
        int highScore = 0; 
        int wave = 0; 
        double waveTimer = 0;
        int zombieCount = 0; 
        
        double rapidFireTimer = 0; bool hasRapidFire = false;
        double shotgunTimer = 0; bool hasShotgun = false; int shotgunLevel = 0;
        double shootCooldown = 0;

        Rectangle btnStart, btnSettings, btnCredits, btnBack;

        List<Zombie> zombies = new List<Zombie>();
        List<Bullet> bullets = new List<Bullet>();
        List<PowerUp> itemsOnGround = new List<PowerUp>();

        Random rng = new Random(); 

        public Game1()
        {
            graphics = new GraphicsDeviceManager(this);
            Content.RootDirectory = "Content";
            IsMouseVisible = true;
            graphics.PreferredBackBufferWidth = 1024;
            graphics.PreferredBackBufferHeight = 768;
        }

        protected override void Initialize()
        {
            playerPosition = new Vector2(1024 / 2, 768 / 2);
            
            int centerX = (1024 - 200) / 2; 
            btnStart = new Rectangle(centerX, 300, 200, 50);
            btnSettings = new Rectangle(centerX, 370, 200, 50);
            btnCredits = new Rectangle(centerX, 440, 200, 50);
            btnBack = new Rectangle(centerX, 600, 200, 50);

            LoadHighScore();
            base.Initialize();
        }

        private void LoadHighScore()
        {
            try { if (File.Exists("highscore.txt")) { int.TryParse(File.ReadAllText("highscore.txt"), out highScore); } } catch { }
        }

        private void SaveHighScore()
        {
            try { File.WriteAllText("highscore.txt", highScore.ToString()); } catch { }
        }

        protected override void LoadContent()
        {
            spriteBatch = new SpriteBatch(GraphicsDevice);
            
            playerTexture = Content.Load<Texture2D>("soldier");
            zombieTexture = Content.Load<Texture2D>("zombie_img");
            bulletTexture = Content.Load<Texture2D>("bullet_img");
            powerupTexture = Content.Load<Texture2D>("box_img");
            gameFont = Content.Load<SpriteFont>("myFont"); 

            try {
                sfxShoot = Content.Load<SoundEffect>("shoot_sfx");
                sfxZombieDie = Content.Load<SoundEffect>("zombie_die");
                sfxPowerUp = Content.Load<SoundEffect>("powerup_sfx");
                sfxMega = Content.Load<SoundEffect>("mega_sfx");
                menuMusic = Content.Load<SoundEffect>("menu_music");
                menuMusicInstance = menuMusic.CreateInstance();
                menuMusicInstance.IsLooped = true;
                menuMusicInstance.Volume = 0.5f;
                menuMusicInstance.Play(); 
            } catch { }

            pixel = new Texture2D(GraphicsDevice, 1, 1);
            pixel.SetData(new[] { Color.White });
        }

        protected override void Update(GameTime gameTime)
        {
            if (Keyboard.GetState().IsKeyDown(Keys.Escape)) Exit();

            switch (currentState)
            {
                case GameState.Menu:     UpdateMenu(); break;
                case GameState.Settings: UpdateSettings(); break;
                case GameState.Credits:  UpdateCredits(); break;
                case GameState.Playing:  UpdateGame(gameTime); break;
                case GameState.GameOver: UpdateGameOver(); break;
            }
            base.Update(gameTime);
        }

        private void UpdateMenu()
        {
            MouseState mouse = Mouse.GetState();
            Rectangle mouseRect = new Rectangle(mouse.X, mouse.Y, 1, 1);

            if (mouseRect.Intersects(btnStart) && mouse.LeftButton == ButtonState.Pressed)
            {
                currentState = GameState.Playing;
                if(menuMusicInstance != null) menuMusicInstance.Stop();
                ResetGame();
            }
            if (mouseRect.Intersects(btnSettings) && mouse.LeftButton == ButtonState.Pressed)
            {
                currentState = GameState.Settings;
            }
            if (mouseRect.Intersects(btnCredits) && mouse.LeftButton == ButtonState.Pressed)
            {
                currentState = GameState.Credits;
            }
        }

        private void UpdateSettings()
        {
            MouseState mouse = Mouse.GetState();
            Rectangle mouseRect = new Rectangle(mouse.X, mouse.Y, 1, 1);
            
            int settingsBtnWidth = 300;
            int settingsBtnX = (1024 - settingsBtnWidth) / 2;

            Rectangle btnMusicToggle = new Rectangle(settingsBtnX, btnStart.Y, settingsBtnWidth, 50); 
            if (mouseRect.Intersects(btnMusicToggle) && mouse.LeftButton == ButtonState.Pressed)
            {
                isMusicOn = !isMusicOn; 
                if(menuMusicInstance != null) {
                    if(isMusicOn) menuMusicInstance.Play(); else menuMusicInstance.Stop();
                }
                System.Threading.Thread.Sleep(200); 
            }

            Rectangle btnDifficulty = new Rectangle(settingsBtnX, btnStart.Y + 70, settingsBtnWidth, 50);
            if (mouseRect.Intersects(btnDifficulty) && mouse.LeftButton == ButtonState.Pressed)
            {
                if (currentDifficulty == Difficulty.Easy) currentDifficulty = Difficulty.Normal;
                else if (currentDifficulty == Difficulty.Normal) currentDifficulty = Difficulty.Hard;
                else currentDifficulty = Difficulty.Easy;
                System.Threading.Thread.Sleep(200);
            }

            if (mouseRect.Intersects(btnBack) && mouse.LeftButton == ButtonState.Pressed)
            {
                currentState = GameState.Menu;
            }
        }

        private void UpdateCredits()
        {
            MouseState mouse = Mouse.GetState();
            Rectangle mouseRect = new Rectangle(mouse.X, mouse.Y, 1, 1);
            if (mouseRect.Intersects(btnBack) && mouse.LeftButton == ButtonState.Pressed)
            {
                currentState = GameState.Menu;
            }
        }

        private void UpdateGameOver()
        {
            if (Keyboard.GetState().IsKeyDown(Keys.R)) { ResetGame(); currentState = GameState.Playing; }
            if (Keyboard.GetState().IsKeyDown(Keys.M)) { currentState = GameState.Menu; if(isMusicOn && menuMusicInstance != null) menuMusicInstance.Play(); }
        }

        private void ResetGame()
        {
            playerHealth = 100; score = 0; wave = 0; waveTimer = 0;
            zombieCount = 0; 
            zombies.Clear(); bullets.Clear(); itemsOnGround.Clear();
            hasShotgun = false; hasRapidFire = false; shotgunLevel = 0;
            playerPosition = new Vector2(1024 / 2, 768 / 2);
        }

        private void UpdateGame(GameTime gameTime)
        {
            if (playerHealth <= 0) 
            { 
                if (score > highScore) { highScore = score; SaveHighScore(); }
                currentState = GameState.GameOver; 
                return; 
            }

            MouseState mouse = Mouse.GetState();
            Vector2 mousePos = new Vector2(mouse.X, mouse.Y);
            Vector2 direction = mousePos - playerPosition;
            playerRotation = (float)Math.Atan2(direction.Y, direction.X); 

            shootCooldown -= gameTime.ElapsedGameTime.TotalSeconds; 
            double delay = hasRapidFire ? 0.08 : 0.25; 

            if (mouse.LeftButton == ButtonState.Pressed && shootCooldown <= 0)
            {
                if(sfxShoot != null) { float pitch = (float)rng.NextDouble() * 0.2f - 0.1f; sfxShoot.Play(0.3f, pitch, 0); }

                Bullet b = new Bullet(); b.position = playerPosition; b.direction = direction; b.direction.Normalize();
                b.rotation = (float)Math.Atan2(b.direction.Y, b.direction.X); bullets.Add(b);

                if (hasShotgun) {
                    CreateBulletWithAngle(b.direction, 0.3f); CreateBulletWithAngle(b.direction, -0.3f); 
                    if (shotgunLevel >= 2) { CreateBulletWithAngle(b.direction, 0.6f); CreateBulletWithAngle(b.direction, -0.6f); }
                }
                shootCooldown = delay;
            }

            if (hasRapidFire) { rapidFireTimer -= gameTime.ElapsedGameTime.TotalSeconds; if (rapidFireTimer <= 0) hasRapidFire = false; }
            if (hasShotgun) { shotgunTimer -= gameTime.ElapsedGameTime.TotalSeconds; if (shotgunTimer <= 0) { hasShotgun = false; shotgunLevel = 0; } }

            for (int i = 0; i < bullets.Count; i++) {
                bullets[i].position += bullets[i].direction * 10; 
                if (bullets[i].position.X < 0 || bullets[i].position.X > 1024 || bullets[i].position.Y < 0 || bullets[i].position.Y > 768) { bullets.RemoveAt(i); i--; }
            }

            if (zombies.Count == 0) {
                waveTimer += gameTime.ElapsedGameTime.TotalSeconds;
                if (waveTimer > 3) {
                    wave++; 
                    int spawnAdd = 2; 
                    if (currentDifficulty == Difficulty.Easy) spawnAdd = 1;
                    if (currentDifficulty == Difficulty.Hard) spawnAdd = 3;
                    zombieCount += spawnAdd; 
                    
                    for (int k = 0; k < zombieCount; k++) {
                        Zombie z = new Zombie(); z.hp = 3; z.maxHp = 3;
                        int side = rng.Next(0, 4); 
                        if (side == 0) z.position = new Vector2(rng.Next(0, 1024), -50); 
                        if (side == 1) z.position = new Vector2(rng.Next(0, 1024), 800); 
                        if (side == 2) z.position = new Vector2(-50, rng.Next(0, 768)); 
                        if (side == 3) z.position = new Vector2(1050, rng.Next(0, 768)); 
                        zombies.Add(z);
                    }
                    waveTimer = 0;
                }
            }

            Rectangle playerRect = new Rectangle((int)playerPosition.X - 20, (int)playerPosition.Y - 20, 40, 40);
            for (int i = 0; i < zombies.Count; i++) {
                Vector2 path = playerPosition - zombies[i].position; zombies[i].rotation = (float)Math.Atan2(path.Y, path.X);
                path.Normalize(); 
                
                float zSpeed = 1.0f; 
                if (currentDifficulty == Difficulty.Easy) zSpeed = 0.8f; 
                if (currentDifficulty == Difficulty.Hard) zSpeed = 1.3f; 

                if (wave > 14) { zSpeed += (wave - 14) * 0.05f; }

                zombies[i].position += path * zSpeed; 

                Rectangle zombieRect = new Rectangle((int)zombies[i].position.X - 20, (int)zombies[i].position.Y - 20, 40, 40);
                
                if (zombieRect.Intersects(playerRect)) { 
                    int dmg = 5; 
                    if (currentDifficulty == Difficulty.Easy) dmg = 2;
                    if (currentDifficulty == Difficulty.Hard) dmg = 10;
                    playerHealth -= dmg; 
                    zombies.RemoveAt(i); i--; continue; 
                }

                for (int j = 0; j < bullets.Count; j++) {
                    Rectangle bulletRect = new Rectangle((int)bullets[j].position.X, (int)bullets[j].position.Y, 10, 10);
                    if (zombieRect.Intersects(bulletRect)) {
                        bullets.RemoveAt(j); zombies[i].hp--; 
                        if (zombies[i].hp <= 0) {
                            if(sfxZombieDie != null) sfxZombieDie.Play(0.5f, 0, 0); 
                            zombies.RemoveAt(i); score += 10;
                            
                            int sans = 0;
                            if (wave <= 14) sans = 15 + wave;
                            else sans = 30 - (wave - 14);
                            if (sans < 5) sans = 5; if (sans > 40) sans = 40; 
                            
                            if (rng.Next(0, 100) < sans) {
                                PowerUp p = new PowerUp(); p.position = new Vector2(zombieRect.X, zombieRect.Y); p.type = rng.Next(1, 4); itemsOnGround.Add(p);
                            } i--; 
                        } break; 
                    }
                }
            }

            Rectangle mouseRect = new Rectangle(mouse.X, mouse.Y, 20, 20); 
            for (int i = 0; i < itemsOnGround.Count; i++) {
                 Rectangle itemRect = new Rectangle((int)itemsOnGround[i].position.X, (int)itemsOnGround[i].position.Y, powerupTexture.Width, powerupTexture.Height);
                 if (itemRect.Intersects(mouseRect)) {
                      bool playedSound = false; 
                      if (itemsOnGround[i].type == 1) { hasRapidFire = true; rapidFireTimer = 5; if(sfxPowerUp!=null) sfxPowerUp.Play(); playedSound = true; } 
                      if (itemsOnGround[i].type == 2) { hasShotgun = true; shotgunTimer = 5; 
                          if (shotgunLevel == 0) shotgunLevel = 1; else if (wave > 10 && shotgunLevel == 1) { shotgunLevel = 2; if(sfxMega!=null) sfxMega.Play(); playedSound = true; }
                          if(!playedSound && sfxPowerUp!=null) sfxPowerUp.Play(); 
                      } 
                      if (itemsOnGround[i].type == 3) { playerHealth += 20; if (playerHealth > playerMaxHealth) playerHealth = playerMaxHealth; if(sfxPowerUp!=null) sfxPowerUp.Play(); }
                      itemsOnGround.RemoveAt(i); i--;
                 }
            }
        }

        private void CreateBulletWithAngle(Vector2 baseDir, float angle) {
            Bullet b = new Bullet(); b.position = playerPosition;
            b.direction = Vector2.Transform(baseDir, Matrix.CreateRotationZ(angle));
            b.rotation = (float)Math.Atan2(b.direction.Y, b.direction.X); bullets.Add(b);
        }

        protected override void Draw(GameTime gameTime)
        {
            GraphicsDevice.Clear(Color.Black); 
            spriteBatch.Begin();

            if (currentState == GameState.Menu) DrawMenu();
            else if (currentState == GameState.Settings) DrawSettings();
            else if (currentState == GameState.Credits) DrawCredits();
            else if (currentState == GameState.Playing) { GraphicsDevice.Clear(Color.DarkGreen); DrawGame(); }
            else if (currentState == GameState.GameOver) { GraphicsDevice.Clear(new Color(50, 0, 0)); DrawGameOver(); }

            spriteBatch.End();
            base.Draw(gameTime);
        }

        private void DrawButton(Rectangle rect, string text)
        {
            MouseState mouse = Mouse.GetState();
            Rectangle mouseRect = new Rectangle(mouse.X, mouse.Y, 1, 1);
            Color color = Color.Gray;
            if (rect.Contains(mouseRect)) color = Color.White; 

            Vector2 size = gameFont.MeasureString(text);
            Vector2 pos = new Vector2(rect.X + (rect.Width - size.X) / 2, rect.Y + (rect.Height - size.Y) / 2);
            spriteBatch.DrawString(gameFont, text, pos, color);
        }

        private void DrawMenu()
        {
            string title = "ZOMBIE INVASION";
            Vector2 titleSize = gameFont.MeasureString(title);
            spriteBatch.DrawString(gameFont, title, new Vector2(1024/2 - titleSize.X, 100), Color.Red, 0f, Vector2.Zero, 2.0f, SpriteEffects.None, 0);

            string hsText = "HIGH SCORE: " + highScore;
            Vector2 hsSize = gameFont.MeasureString(hsText);
            spriteBatch.DrawString(gameFont, hsText, new Vector2(1024/2 - hsSize.X/2, 200), Color.Gold);

            DrawButton(btnStart, "START");
            DrawButton(btnSettings, "SETTINGS");
            DrawButton(btnCredits, "CREDITS");
        }

        private void DrawSettings()
        {
            string title = "SETTINGS";
            Vector2 titleSize = gameFont.MeasureString(title);
            spriteBatch.DrawString(gameFont, title, new Vector2(1024/2 - titleSize.X/2, 100), Color.Yellow);

            int settingsBtnWidth = 300;
            int settingsBtnX = (1024 - settingsBtnWidth) / 2;

            string musicText = "MUSIC: " + (isMusicOn ? "ON" : "OFF");
            Rectangle btnMusic = new Rectangle(settingsBtnX, btnStart.Y, settingsBtnWidth, 50);
            DrawButton(btnMusic, musicText);

            string diffText = "DIFFICULTY: " + currentDifficulty.ToString().ToUpper();
            Rectangle btnDifficulty = new Rectangle(settingsBtnX, btnStart.Y + 70, settingsBtnWidth, 50);
            DrawButton(btnDifficulty, diffText);

            DrawButton(btnBack, "BACK");
        }

        private void DrawCredits()
        {
            string title = "CREDITS";
            Vector2 titleSize = gameFont.MeasureString(title);
            spriteBatch.DrawString(gameFont, title, new Vector2(1024/2 - titleSize.X/2, 100), Color.Yellow);

            string names = "Efe Koseoglu\n\n&\n\nOzgur Cenker Akkaya";
            Vector2 nameSize = gameFont.MeasureString(names);
            spriteBatch.DrawString(gameFont, names, new Vector2(1024/2 - nameSize.X/2, 250), Color.White);

            DrawButton(btnBack, "BACK");
        }

        private void DrawGameOver()
        {
            string msg = "GAME OVER";
            string scoreMsg = "YOUR SCORE: " + score;
            string hsMsg = "HIGH SCORE: " + highScore; 
            string restartMsg = "PRESS [R] TO RESTART";
            string menuMsg = "PRESS [M] FOR MENU";

            Vector2 center = new Vector2(1024/2, 768/2);
            spriteBatch.DrawString(gameFont, msg, center - new Vector2(100, 150), Color.Red, 0f, Vector2.Zero, 2.0f, SpriteEffects.None, 0);
            spriteBatch.DrawString(gameFont, scoreMsg, center - new Vector2(80, 50), Color.White);
            spriteBatch.DrawString(gameFont, hsMsg, center - new Vector2(80, 0), Color.Gold);
            spriteBatch.DrawString(gameFont, restartMsg, center + new Vector2(-100, 80), Color.Gray);
            spriteBatch.DrawString(gameFont, menuMsg, center + new Vector2(-100, 110), Color.Gray);
        }

        private void DrawGame()
        {
            foreach (var z in zombies) {
                Vector2 origin = new Vector2(zombieTexture.Width/2, zombieTexture.Height/2);
                spriteBatch.Draw(zombieTexture, z.position, null, Color.White, z.rotation, origin, 1.0f, SpriteEffects.None, 0);
                spriteBatch.Draw(pixel, new Rectangle((int)z.position.X-20, (int)z.position.Y-40, 40, 5), Color.Red);
                float pct = (float)z.hp/z.maxHp; spriteBatch.Draw(pixel, new Rectangle((int)z.position.X-20, (int)z.position.Y-40, (int)(40*pct), 5), Color.LimeGreen);
            }
            
            foreach (var item in itemsOnGround) {
                Color c = Color.White; string l = "";
                if(item.type==1){c=Color.Yellow;l="RAPID";} if(item.type==2){c=Color.Red;l="SHOTGUN";} if(item.type==3){c=Color.LimeGreen;l="HEAL";}
                
                spriteBatch.Draw(powerupTexture, item.position, c);
                
                Vector2 sz = gameFont.MeasureString(l); 
                float textX = item.position.X + (powerupTexture.Width / 2) - (sz.X / 2);
                
                // BURASI DEĞİŞTİ: - 55 (30 + 25)
                float textY = (item.position.Y + (powerupTexture.Height / 2) - (sz.Y / 2)) - 55;
                
                spriteBatch.DrawString(gameFont, l, new Vector2(textX, textY), Color.White);
            }

            foreach (var b in bullets) {
                Vector2 origin = new Vector2(bulletTexture.Width/2, bulletTexture.Height/2);
                spriteBatch.Draw(bulletTexture, b.position, null, Color.Black, b.rotation, origin, 1.0f, SpriteEffects.None, 0);
            }
            Vector2 pOrg = new Vector2(playerTexture.Width/2, playerTexture.Height/2);
            spriteBatch.Draw(playerTexture, playerPosition, null, Color.White, playerRotation, pOrg, 1.0f, SpriteEffects.None, 0);
            spriteBatch.Draw(pixel, new Rectangle((int)playerPosition.X-25, (int)playerPosition.Y-50, 50, 10), Color.Red);
            float mpct = (float)playerHealth/playerMaxHealth; if(mpct<0)mpct=0;
            spriteBatch.Draw(pixel, new Rectangle((int)playerPosition.X-25, (int)playerPosition.Y-50, (int)(50*mpct), 10), Color.LimeGreen);

            spriteBatch.DrawString(gameFont, "SCORE: " + score, new Vector2(10, 10), Color.White);
            spriteBatch.DrawString(gameFont, "WAVE: " + wave, new Vector2(900, 10), Color.White);
            spriteBatch.DrawString(gameFont, "HP: " + playerHealth, new Vector2(10, 40), Color.White);

            float ty = playerPosition.Y - 80;
            if (hasRapidFire) { string t = "MACHINE GUN !!!"; Vector2 sz = gameFont.MeasureString(t); spriteBatch.DrawString(gameFont, t, new Vector2(playerPosition.X-sz.X/2, ty), Color.Yellow); ty-=30; }
            if (hasShotgun) { string t = shotgunLevel==2?"MEGA SHOTGUN !!!":"SHOTGUN"; Color cl = shotgunLevel==2?Color.Orange:Color.Red; Vector2 sz = gameFont.MeasureString(t); spriteBatch.DrawString(gameFont, t, new Vector2(playerPosition.X-sz.X/2, ty), cl); }
        }
    }
    class Zombie { public Vector2 position; public int hp; public int maxHp; public float rotation; }
    class Bullet { public Vector2 position; public Vector2 direction; public float rotation; }
    class PowerUp { public Vector2 position; public int type; }
}