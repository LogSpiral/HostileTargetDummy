using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria.ModLoader;
using Terraria;
using Terraria.ID;
using System.IO;
using Terraria.DataStructures;
using Terraria.GameContent.Tile_Entities;
using Microsoft.Xna.Framework;
using Terraria.Enums;
using Terraria.ObjectData;
using Microsoft.Xna.Framework.Graphics;
using Terraria.GameContent;
using rail;
using Terraria.Audio;
using Terraria.ModLoader.IO;
namespace HostileTargetDummy
{
    // Please read https://github.com/tModLoader/tModLoader/wiki/Basic-tModLoader-Modding-Guide#mod-skeleton-contents for more information about the various files in a mod.
    public class HostileTargetDummy : Mod
    {
        public override void Load()
        {
            On_NPC.CanBeChasedBy += On_NPC_CanBeChasedBy;
            base.Load();
        }
        public override void Unload()
        {
            On_NPC.CanBeChasedBy -= On_NPC_CanBeChasedBy;

            base.Unload();
        }
        private bool On_NPC_CanBeChasedBy(On_NPC.orig_CanBeChasedBy orig, NPC self, object attacker, bool ignoreDontTakeDamage)
        {
            return (self?.ModNPC is HostileDummy_NPC hostileDummy && hostileDummy.UseHostileMode) /*|| self?.ModNPC is ConvenientDummy_NPC */|| orig.Invoke(self, attacker, ignoreDontTakeDamage);
        }
        public override void HandlePacket(BinaryReader reader, int whoAmI)
        {
            ushort index = reader.ReadUInt16();
            bool state = reader.ReadBoolean();
            var npc = Main.npc[index];
            if (npc.ModNPC is HostileDummy_NPC hostileDummy)
            {
                hostileDummy.UseHostileMode = state;

                ((HostileDummyTileEntity)TileEntity.ByPosition[new Point16((int)npc.ai[0], (int)npc.ai[1])]).hostileCache = state;
            }
            if (Main.netMode == NetmodeID.Server)
            {
                var packet = GetPacket();
                packet.Write(index);
                packet.Write(state);
                packet.Send(-1, whoAmI);
            }
            base.HandlePacket(reader, whoAmI);
        }
    }
    public class DummyStaff : ModItem
    {
        public override void SetDefaults()
        {
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.useTime = Item.useAnimation = 24;
            Item.rare = ItemRarityID.Green;
            Item.value = Item.sellPrice(0, 0, 2);

            base.SetDefaults();
        }
        public override bool? UseItem(Player player)
        {
            if (Main.netMode != NetmodeID.Server && player.itemAnimation == player.itemAnimationMax && player.whoAmI == Main.myPlayer)
            {
                Point16 coord = Main.MouseWorld.ToTileCoordinates16();
                Tile tile = Main.tile[coord.X, coord.Y];
                coord -= new Point16(tile.TileFrameX % 36 / 18, tile.TileFrameY % 54 / 18);
                if (!(TileEntity.ByPosition.TryGetValue(coord, out TileEntity entity) && entity is HostileDummyTileEntity hostileDummyTileEntity && Main.npc[hostileDummyTileEntity.npc]?.ModNPC is HostileDummy_NPC hostileDummy))
                    goto label;
                hostileDummy.UseHostileMode ^= true;
                hostileDummyTileEntity.hostileCache = hostileDummy.UseHostileMode;
                SoundEngine.PlaySound(SoundID.DD2_BallistaTowerShot);
                if (Main.netMode == NetmodeID.MultiplayerClient)
                {
                    var packet = Mod.GetPacket();
                    packet.Write((ushort)hostileDummyTileEntity.npc);
                    packet.Write(hostileDummy.UseHostileMode);
                    packet.Send();
                    //Main.NewText("·¢ËÍ!");
                }
            }
        label:
            return base.UseItem(player);
        }
        public override Vector2? HoldoutOffset()
        {
            return new Vector2(-4, 0);
        }
        public override void AddRecipes()
        {
            CreateRecipe().AddIngredient<HostileDummy>().AddIngredient(ItemID.TargetDummy).AddIngredient(ItemID.Wood, 10).AddTile(TileID.WorkBenches).Register();
            base.AddRecipes();
        }
    }
    public class HostileDummy : ModItem
    {
        public override void SetDefaults()
        {
            Item.rare = ItemRarityID.Green;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.useTurn = true;
            Item.useAnimation = 15;
            Item.useTime = 10;
            Item.autoReuse = true;
            Item.maxStack = Item.CommonMaxStack;
            Item.consumable = true;
            Item.createTile = ModContent.TileType<HostileDummyTile>();
            Item.width = 20;
            Item.height = 30;
            Item.value = Item.sellPrice(0, 0, 1, 50);
            base.SetDefaults();
        }
        public override void AddRecipes()
        {
            CreateRecipe().AddIngredient(ItemID.DemoniteOre).AddIngredient(ItemID.TargetDummy).Register();
            CreateRecipe().AddIngredient(ItemID.CrimtaneOre).AddIngredient(ItemID.TargetDummy).Register();
            base.AddRecipes();
        }
    }
    public class HostileDummyTile : ModTile
    {
        public override void SetStaticDefaults()
        {
            Main.tileFrameImportant[Type] = true;

            TileObjectData.newTile.CopyFrom(TileObjectData.Style2xX);
            var dummy = ModContent.GetInstance<HostileDummyTileEntity>();
            TileObjectData.newTile.HookPostPlaceMyPlayer = new PlacementHook(dummy.Hook_AfterPlacement, -1, 0, processedCoordinates: false);
            TileObjectData.newTile.Direction = TileObjectDirection.PlaceLeft;
            TileObjectData.newTile.StyleMultiplier = 2;
            TileObjectData.newTile.StyleWrapLimit = 2;
            TileObjectData.newTile.DrawYOffset = 2;

            TileObjectData.newTile.Height = 3;
            TileObjectData.newTile.Origin = new Point16(1, 2);
            TileObjectData.newTile.CoordinateHeights = new[] { 16, 16, 18 };


            TileObjectData.newAlternate.CopyFrom(TileObjectData.newTile);
            TileObjectData.newAlternate.Direction = TileObjectDirection.PlaceRight;
            TileObjectData.addAlternate(1);
            TileObjectData.addTile(Type);
            AnimationFrameHeight = 54;

            base.SetStaticDefaults();
        }
        public override void KillMultiTile(int i, int j, int frameX, int frameY)
        {
            // We need to clean up after ourselves, since this is still a "unique" tile, separate from Vanilla Pylons, so we must kill the TileEntity.
            ModContent.GetInstance<HostileDummyTileEntity>().Kill(i, j);
        }
        public override bool PreDraw(int i, int j, SpriteBatch spriteBatch)
        {
            Tile tile = Main.tile[i, j];
            if (ModTileEntity.ByPosition.TryGetValue(new Point16(i - (tile.TileFrameX % 36) / 18, j - (tile.TileFrameY % 54) / 18), out TileEntity entity) && entity is HostileDummyTileEntity hostileDummy && hostileDummy.npc != -1)
            {
                Vector2 zero = Main.drawToScreen ? Vector2.Zero : new Vector2(Main.offScreenRange);
                int height = tile.TileFrameY % AnimationFrameHeight == 36 ? 18 : 16;
                int frameYOffset = Main.npc[hostileDummy.npc].frame.Y;// * AnimationFrameHeight;
                Vector2 pos = new Vector2(i * 16 - (int)Main.screenPosition.X, j * 16 - (int)Main.screenPosition.Y + 2) + zero;
                Rectangle frame = new Rectangle(tile.TileFrameX, tile.TileFrameY + frameYOffset, 16, height);
                Color light = Lighting.GetColor(i, j);
                bool flag = Main.npc[hostileDummy.npc]?.ModNPC is HostileDummy_NPC hostileDummy_NPC && hostileDummy_NPC.UseHostileMode;
                if (flag)
                {
                    spriteBatch.Draw(
    TextureAssets.Tile[Type].Value,
    pos + Main.rand.NextVector2Unit() * Main.rand.NextFloat(4f),
    frame,
    (light * .5f) with { R = light.R }, 0f, default, 1f, SpriteEffects.None, 0f);
                }


                spriteBatch.Draw(
                    TextureAssets.Tile[Type].Value,
                    pos,
                    frame,
                    light, 0f, default, 1f, SpriteEffects.None, 0f);
            }

            return false;
        }

    }
    public class HostileDummy_NPC : ModNPC
    {
        public override void ModifyHoverBoundingBox(ref Rectangle boundingBox)
        {
            boundingBox = default;
            base.ModifyHoverBoundingBox(ref boundingBox);
        }
        public override void FindFrame(int frameHeight)
        {
            int num180 = (int)NPC.localAI[1];
            if (Framing.GetTileSafely((int)NPC.ai[0], (int)NPC.ai[1]).TileFrameX >= 36)
                num180 *= -1;

            if (NPC.localAI[0] > 24f)
                NPC.localAI[0] = 24f;

            if (NPC.localAI[0] > 0f)
                NPC.localAI[0] -= 1f;

            if (NPC.localAI[0] < 0f)
                NPC.localAI[0] = 0f;

            int num181 = ((num180 == -1) ? 4 : 6);
            int num182 = (int)NPC.localAI[0] / num181;
            if (NPC.localAI[0] % (float)num181 != 0f)
                num182++;

            if (num182 != 0 && num180 == 1)
                num182 += 5;

            NPC.frame.Y = num182 * 54;
            base.FindFrame(frameHeight);
        }
        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            return false;
            return base.PreDraw(spriteBatch, screenPos, drawColor);
        }
        public override void SetStaticDefaults()
        {
            Main.npcFrameCount[NPC.type] = 11;

            base.SetStaticDefaults();
        }
        public bool UseHostileMode = true;
        public override void SetDefaults()
        {
            NPC.width = 18;
            NPC.height = 40;
            NPC.aiStyle = -1;
            NPC.damage = 0;
            NPC.defense = 0;
            NPC.lifeMax = 1000;
            NPC.HitSound = SoundID.NPCHit15;
            NPC.DeathSound = SoundID.NPCDeath2;
            NPC.knockBackResist = 0f;
            NPC.value = 0f;
            NPC.immortal = true;
            NPC.netAlways = true;
            base.SetDefaults();
        }
        public override void OnHitByItem(Player player, Item item, NPC.HitInfo hit, int damageDone)
        {
            NPC.localAI[0] = damageDone;
            if (NPC.localAI[0] < 20f)
                NPC.localAI[0] = 20f;

            if (NPC.localAI[0] > 120f)
                NPC.localAI[0] = 120f;

            NPC.localAI[1] = hit.HitDirection;
            base.OnHitByItem(player, item, hit, damageDone);
        }
        public override void OnHitByProjectile(Projectile projectile, NPC.HitInfo hit, int damageDone)
        {
            NPC.localAI[0] = damageDone;
            if (NPC.localAI[0] < 20f)
                NPC.localAI[0] = 20f;

            if (NPC.localAI[0] > 120f)
                NPC.localAI[0] = 120f;

            NPC.localAI[1] = hit.HitDirection;
            base.OnHitByProjectile(projectile, hit, damageDone);
        }
        public override void AI()
        {
            if (Main.rand.NextBool(20))
            {
                switch (Main.rand.Next(15, 18))
                {
                    case 15:
                        NPC.HitSound = SoundID.NPCHit15;
                        break;
                    case 16:
                        NPC.HitSound = SoundID.NPCHit16;
                        break;
                    case 17:
                        NPC.HitSound = SoundID.NPCHit17;
                        break;
                }
            }

            if (Main.netMode == 1)
                return;

            bool inactive = false;
            int num1449 = (int)NPC.ai[0];
            int num1450 = (int)NPC.ai[1];
            if (!inactive && (!Main.tile[num1449, num1450].HasTile || Main.tile[num1449, num1450].TileType != ModContent.TileType<HostileDummyTile>()))
                inactive = true;

            if (!inactive && (NPC.target == 255 || Main.player[NPC.target].dead || Vector2.Distance(NPC.Center, Main.player[NPC.target].Center) > 160000f))
            {
                NPC.TargetClosest(faceTarget: false);
                if (NPC.target == 255 || Main.player[NPC.target].dead || Vector2.Distance(NPC.Center, Main.player[NPC.target].Center) > 160000f)
                    inactive = true;
            }

            if (inactive)
            {
                NPC.life = 0;
                NPC.HitEffect();
                NPC.active = false;
                int num1451 = ModContent.GetInstance<HostileDummyTileEntity>().Find((int)NPC.ai[0], (int)NPC.ai[1]);
                if (num1451 != -1)
                    ((HostileDummyTileEntity)TileEntity.ByID[num1451]).Deactivate();
            }
            base.AI();
        }
    }
    public class HostileDummyTileEntity : ModTileEntity
    {
        private static Dictionary<int, Rectangle> playerBox = new Dictionary<int, Rectangle>();
        private static bool playerBoxFilled;
        public int npc;
        public bool hostileCache = true;
        public override void PreGlobalUpdate()
        {
            ClearBoxes();
            base.PreGlobalUpdate();
        }
        public override bool IsTileValidForEntity(int x, int y) => ValidTile(x, y);
        public override void SaveData(TagCompound tag)
        {
            tag["UseHostile"] = hostileCache;
            base.SaveData(tag);
        }
        public override void LoadData(TagCompound tag)
        {
            if (tag.TryGet<bool>("UseHostile", out bool usehostile))
                hostileCache = usehostile;
            base.LoadData(tag);
        }
        public static void ClearBoxes()
        {
            playerBox.Clear();
            playerBoxFilled = false;
        }

        public override void Update()
        {
            Rectangle value = new Rectangle(0, 0, 32, 48);
            value.Inflate(1600, 1600);
            int x = value.X;
            int y = value.Y;
            if (npc != -1)
            {
                if (!Main.npc[npc].active || Main.npc[npc].type != ModContent.NPCType<HostileDummy_NPC>() || Main.npc[npc].ai[0] != (float)Position.X || Main.npc[npc].ai[1] != (float)Position.Y)
                    Deactivate();

                return;
            }

            FillPlayerHitboxes();
            value.X = Position.X * 16 + x;
            value.Y = Position.Y * 16 + y;
            bool flag = false;
            foreach (KeyValuePair<int, Rectangle> item in playerBox)
            {
                if (item.Value.Intersects(value))
                {
                    flag = true;
                    break;
                }
            }

            if (flag)
                Activate();
        }

        private static void FillPlayerHitboxes()
        {
            if (playerBoxFilled)
                return;

            for (int i = 0; i < 255; i++)
            {
                if (Main.player[i].active)
                    playerBox[i] = Main.player[i].getRect();
            }

            playerBoxFilled = true;
        }

        public static bool ValidTile(int x, int y)
        {
            if (!Main.tile[x, y].HasTile || Main.tile[x, y].TileType != ModContent.TileType<HostileDummyTile>() || Main.tile[x, y].TileFrameY != 0 || Main.tile[x, y].TileFrameX % 36 != 0)
                return false;

            return true;
        }

        public HostileDummyTileEntity()
        {
            npc = -1;
        }
        public override int Hook_AfterPlacement(int x, int y, int type, int style, int direction, int alternate)
        {
            TileObjectData tileData = TileObjectData.GetTileData(type, style, alternate);
            int topLeftX = x - tileData.Origin.X;
            int topLeftY = y - tileData.Origin.Y;
            if (Main.netMode == NetmodeID.MultiplayerClient)
            {

                NetMessage.SendTileSquare(Main.myPlayer, topLeftX, topLeftY, tileData.Width, tileData.Height);
                NetMessage.SendData(MessageID.TileEntityPlacement, -1, -1, null, topLeftX, topLeftY, Type);
                return -1;
            }

            return Place(topLeftX, topLeftY);
        }


        public override void NetReceive(BinaryReader reader)
        {
            npc = reader.ReadInt16();

            base.NetReceive(reader);
        }
        public override void NetSend(BinaryWriter writer)
        {
            writer.Write((short)npc);

            base.NetSend(writer);
        }
        public void Activate()
        {
            int num = NPC.NewNPC(new EntitySource_TileEntity(this), Position.X * 16 + 16, Position.Y * 16 + 48, ModContent.NPCType<HostileDummy_NPC>(), 100);
            Main.npc[num].ai[0] = Position.X;
            Main.npc[num].ai[1] = Position.Y;
            Main.npc[num].netUpdate = true;
            (Main.npc[num].ModNPC as HostileDummy_NPC).UseHostileMode = hostileCache;
            npc = num;
            if (Main.netMode != NetmodeID.MultiplayerClient)
                NetMessage.SendData(MessageID.TileEntitySharing, -1, -1, null, ID, Position.X, Position.Y);
        }

        public void Deactivate()
        {
            if (npc != -1)
                Main.npc[npc].active = false;

            npc = -1;
            if (Main.netMode != NetmodeID.MultiplayerClient)
                NetMessage.SendData(MessageID.TileEntitySharing, -1, -1, null, ID, Position.X, Position.Y);
        }

        public override string ToString() => Position.X + "x  " + Position.Y + "y npc: " + npc;


    }

    /*public class ConvenientDummy : ModItem
    {
        public override void SetDefaults()
        {
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.useTime = Item.useAnimation = 24;
            Item.rare = ItemRarityID.Green;
            Item.value = Item.sellPrice(0, 0, 2);
            base.SetDefaults();
        }
        public override bool? UseItem(Player player)
        {
            if (player.itemAnimation == player.itemAnimationMax)
            {
                if (player.altFunctionUse == 2)
                {
                    foreach (var npc in Main.npc)
                        if (npc?.ModNPC is ConvenientDummy_NPC)
                        {
                            npc.life = 0;
                            npc.HitEffect();
                            npc.active = false;
                        }
                    SoundEngine.PlaySound(SoundID.DD2_KoboldExplosion);
                }
                else
                {
                    var mplr = player.GetModPlayer<SyncPlayerMouse>();
                    var slot = NPC.NewNPC(player.GetSource_FromThis(), (int)mplr.mouse.X, (int)mplr.mouse.Y, ModContent.NPCType<ConvenientDummy_NPC>(), 100);
                    SoundEngine.PlaySound(SoundID.DD2_BallistaTowerShot);
                }
            }
            return base.UseItem(player);
        }
        public override bool AltFunctionUse(Player player)
        {
            return true;
        }
        public override void AddRecipes()
        {
            CreateRecipe().AddIngredient<HostileDummy>().AddIngredient(ItemID.Wood, 5).AddTile(TileID.WorkBenches).Register();
            base.AddRecipes();
        }
    }
    public class ConvenientDummy_NPC : ModNPC
    {
        //public override void SendExtraAI(BinaryWriter writer)
        //{
        //    writer.Write(UseHostileMode);
        //    base.SendExtraAI(writer);
        //}
        //public override void ReceiveExtraAI(BinaryReader reader)
        //{
        //    UseHostileMode = reader.ReadBoolean();
        //    base.ReceiveExtraAI(reader);
        //}
        public override void ModifyHoverBoundingBox(ref Rectangle boundingBox)
        {
            boundingBox = default;
            base.ModifyHoverBoundingBox(ref boundingBox);
        }
        public override void FindFrame(int frameHeight)
        {
            int num180 = (int)NPC.localAI[1];
            if (Framing.GetTileSafely((int)NPC.ai[0], (int)NPC.ai[1]).TileFrameX >= 36)
                num180 *= -1;

            if (NPC.localAI[0] > 24f)
                NPC.localAI[0] = 24f;

            if (NPC.localAI[0] > 0f)
                NPC.localAI[0] -= 1f;

            if (NPC.localAI[0] < 0f)
                NPC.localAI[0] = 0f;

            int num181 = ((num180 == -1) ? 4 : 6);
            int num182 = (int)NPC.localAI[0] / num181;
            if (NPC.localAI[0] % (float)num181 != 0f)
                num182++;

            if (num182 != 0 && num180 == 1)
                num182 += 5;

            NPC.frame.Y = num182 * frameHeight;
            base.FindFrame(frameHeight);
        }
        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            //return false;
            return base.PreDraw(spriteBatch, screenPos, drawColor);
        }
        public override void SetStaticDefaults()
        {
            Main.npcFrameCount[NPC.type] = 11;

            base.SetStaticDefaults();
        }
        //public bool UseHostileMode = true;
        public override void SetDefaults()
        {
            NPC.width = 18;
            NPC.height = 40;
            NPC.aiStyle = -1;
            NPC.damage = 0;
            NPC.defense = 0;
            NPC.lifeMax = 1000;
            NPC.HitSound = SoundID.NPCHit15;
            NPC.DeathSound = SoundID.NPCDeath2;
            NPC.knockBackResist = 0f;
            NPC.value = 0f;
            NPC.immortal = true;
            NPC.netAlways = true;
            NPC.noGravity = true;
            base.SetDefaults();
        }
        public override void OnHitByItem(Player player, Item item, NPC.HitInfo hit, int damageDone)
        {
            NPC.localAI[0] = damageDone;
            if (NPC.localAI[0] < 20f)
                NPC.localAI[0] = 20f;

            if (NPC.localAI[0] > 120f)
                NPC.localAI[0] = 120f;

            NPC.localAI[1] = hit.HitDirection;
            base.OnHitByItem(player, item, hit, damageDone);
        }
        public override void OnHitByProjectile(Projectile projectile, NPC.HitInfo hit, int damageDone)
        {
            NPC.localAI[0] = damageDone;
            if (NPC.localAI[0] < 20f)
                NPC.localAI[0] = 20f;

            if (NPC.localAI[0] > 120f)
                NPC.localAI[0] = 120f;

            NPC.localAI[1] = hit.HitDirection;
            base.OnHitByProjectile(projectile, hit, damageDone);
        }
        public override void AI()
        {
            if (Main.rand.NextBool(20))
            {
                switch (Main.rand.Next(15, 18))
                {
                    case 15:
                        NPC.HitSound = SoundID.NPCHit15;
                        break;
                    case 16:
                        NPC.HitSound = SoundID.NPCHit16;
                        break;
                    case 17:
                        NPC.HitSound = SoundID.NPCHit17;
                        break;
                }
            }
            base.AI();
        }
    }*/
    /*public class SyncPlayerMouse : ModPlayer
    {
        public Vector2 mouse;
        public override void PostUpdate()
        {
            if (Main.netMode != NetmodeID.Server)
            {
                mouse = Main.MouseWorld;
                if (Main.netMode == NetmodeID.MultiplayerClient && Main.myPlayer == Player.whoAmI)
                {
                    var packet = Mod.GetPacket();
                    packet.Write((byte)1);
                    packet.Write(Player.whoAmI);
                    packet.WriteVector2(mouse);
                    packet.Send();
                }

            }
            base.PostUpdate();
        }
    }*/
}
