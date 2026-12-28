using System.Diagnostics;
using Godot;
using Godot.Collections;

namespace Underworld
{
    public partial class uimanager : Node2D
    {
        [ExportGroup("View")]
        [Export] public Camera3D cam;
        //[Export] public Node3D freelook;

        [Export] public TextureRect uwviewport;
        [Export] public SubViewport uwsubviewport;

        [Export] public SubViewport uwsubviewport_world;
        [Export] public SubViewport uwsubviewport_sprites;
        [Export] public SubViewport uwsubviewport_objectinfo;
        [Export] public TextureRect textureobjectinfo;

        //[Export] public TextureRect combinedview;

        [Export] public mouseCursor mousecursor;
        [Export] public CanvasLayer uw1UI;
        [Export] public CanvasLayer uw2UI;

        [Export] public TextureRect mainwindowUW1;
        [Export] public TextureRect mainwindowUW2;


        public static bool Fullscreen = false; //someday

        public static float ViewPortMouseXPos;
        public static float ViewPortMouseYPos;

        public static float Window3DLeftBorder
        {
            get
            {
                if (UWClass._RES == UWClass.GAME_UW2)
                {
                    return 16f;
                }
                else
                {
                    return 52f;
                }
            }
        }

        public static int Window3DMaxX
        {
            get
            {
                if (UWClass._RES == UWClass.GAME_UW2)
                {
                    return 208;
                }
                else
                {
                    return 172;
                }
            }
        }

        public static int Window3DMaxY
        {
            get
            {
                if (UWClass._RES == UWClass.GAME_UW2)
                {
                    return 128;
                }
                else
                {
                    return 113;
                }
            }
        }

        public static int Window3DHeadingAdjust
        {
            get
            {
                if (UWClass._RES == UWClass.GAME_UW2)
                {
                    return 104;
                }
                else
                {
                    return 86;
                }
            }
        }

        public static int Window3DPitchAdjust
        {
            get
            {
                if (UWClass._RES == UWClass.GAME_UW2)
                {
                    return 64;
                }
                else
                {
                    return 56;
                }
            }
        }

        public static int Window3DDropThreshold
        {
            get
            {
                if (UWClass._RES == UWClass.GAME_UW2)
                {
                    return 42;
                }
                else
                {
                    return 37;
                }
            }
        }

        private void InitViews()
        {
            switch (UWClass._RES)
            {
                case UWClass.GAME_UW2:
                    mainwindowUW2.Texture = bitmaps.LoadImageAt(BytLoader.UW2ThreeDWin_BYT, true);
                    if (!Fullscreen)
                    {
                        uwviewport.SetSize(new Vector2(840f, 512f));
                        uwviewport.Position = new Vector2(62f, 62f);
                        //uwsubviewport.Size = new Vector2I(840, 512);
                        uimanager.instance.uwsubviewport_world.Size = new Vector2I(840, 512);
                        uimanager.instance.uwsubviewport_sprites.Size = new Vector2I(840, 512);
                        uimanager.instance.uwsubviewport_objectinfo.Size = new Vector2I(840, 512);
                        uimanager.instance.textureobjectinfo.Position = uwviewport.Position;
                        uimanager.instance.textureobjectinfo.Size = uwviewport.Size;
                    }
                    break;
                default:

                    mainwindowUW1.Texture = bitmaps.LoadImageAt(BytLoader.MAIN_BYT, true);
                    if (!Fullscreen)
                    {
                        uwviewport.SetSize(new Vector2(700f, 456f));
                        uwviewport.Position = new Vector2(200f, 72f);
                        //.SetSize(new Vector2(700f, 456f));
                        //uwsubviewport.Size = new Vector2I(700, 456);
                        uimanager.instance.uwsubviewport_world.Size = new Vector2I(700, 456);
                        uimanager.instance.uwsubviewport_sprites.Size = new Vector2I(700, 456);
                        uimanager.instance.uwsubviewport_objectinfo.Size = new Vector2I(700, 456);
                        uimanager.instance.textureobjectinfo.Position = uwviewport.Position;
                        uimanager.instance.textureobjectinfo.Size = uwviewport.Size;
                    }
                    break;
            }
        }


        /// <summary>
		/// Checks if the mouse cursor is over the viewport
		/// </summary>
		/// <returns></returns>
		public static bool IsMouseInViewPort()
        {
            var viewportmouspos = instance.uwviewport.GetLocalMousePosition();
            if (
                (viewportmouspos.X >= 0) && (viewportmouspos.Y >= 0)
                &&
                (viewportmouspos.X <= instance.uwviewport.Size.X) && (viewportmouspos.Y <= instance.uwviewport.Size.Y)
                )
            {
                return true;
            }
            else
            {
                return false;
            }
        }


        public static int? StepArrowAt(Vector2 position)
        {
            if (Fullscreen)
            {
                return null;
            }
            var x = (int)(position.X / 4);
            var y = 199 - (int)(position.Y / 4);
            if (UWClass._RES == UWClass.GAME_UW2)
            {
                if (((x >= 0x5B) && (x <= 0x94) && (y >= 0x22) && (y <= 0x34))
                    || ((x >= 0xA9) && (x <= 0xDF) && (y >= 0x22) && (y <= 0x34)))
                {
                    return null;
                }
            }
            if ((x >= 0x6B) && (x <= 0x7B) && (y >= 0x21) && (y <= 0x2F))
            {
                return -1;
            }
            if ((x >= 0x82) && (x <= 0x92) && (y >= 0x1F) && (y <= 0x2C))
            {
                return 0;
            }
            if ((x >= 0x9B) && (x <= 0xAA) && (y >= 0x21) && (y <= 0x2F))
            {
                return 1;
            }
            return null;
        }

        public static void ClickOnViewPort(InputEventMouseButton eventMouseButton)
        {
            if (!InGame) { return; }
            //store these values for use in throw and spell casting events
            var clickPosition = eventMouseButton.Position;
            if (main.MouseLookActive && instance != null)
            {
                clickPosition = instance.uwviewport.GetGlobalRect().GetCenter();
            }
            ViewPortMouseXPos = clickPosition.X;
            ViewPortMouseYPos = clickPosition.Y;
            if (uimanager.InteractionMode == InteractionModes.ModeAttack)
            {
                return;//no more needs to be done.
            }

            bool LeftClick = (eventMouseButton.ButtonIndex == MouseButton.Left);
            //Debug.Print($"{eventMouseButton.Position.X},{eventMouseButton.Position.Y}");
            //Dictionary result = DoRayCast(eventMouseButton.Position, RayDistance, out Vector3 rayOrigin);
            var text = (Texture2D)uimanager.instance.uwsubviewport_objectinfo.GetTexture();
            //text.GetImage().SavePng("c:\\temp\\testobjectinfo.png");
            //var vi = new Vector2I((int)(ViewPortMouseXPos / text.GetWidth()), (int)(ViewPortMouseYPos / text.GetHeight()));
            var mouse = uimanager.instance.uwviewport.GetLocalMousePosition();
            if (main.MouseLookActive)
            {//free-look clicks come from the centre marker, not the captured pointer
                mouse = (Vector2)uimanager.instance.uwviewport.Size * 0.5f;
            }
            var pixel = text.GetImage().GetPixel((int)mouse.X, (int)mouse.Y);//


            //do projectiles first.
            if (SpellCasting.currentSpell != null)
            {
                //try can cast the current spell if class 5
                if (SpellCasting.currentSpell.SpellMajorClass == 5)
                {
                    SpellCasting.CastMagicProjectile(playerdat.playerObject, SpellCasting.currentSpell.SpellMinorClass);
                    return;
                }
            }

            //then try and drop/throw
            if (playerdat.ObjectInHand != -1)
            {
                //something is held. try and drop or throw it
                var objToThrow = UWTileMap.current_tilemap.LevelObjects[playerdat.ObjectInHand];
                var itemid = objToThrow.item_id;
                if (pickup.DropObjectByPlayer(objToThrow, true))
                {
                    playerdat.ObjectInHand = -1;
                    instance.mousecursor.SetCursorToCursor();
                    pickup.DropSpecialCases(itemid);//primarily handle moonstones                    
                }
                return;
            }

            if (pixel.R8 == 0)
            {
                var pitemindex = (pixel.B8 << 8) | pixel.G8;
                if ((pitemindex > 0) && (pitemindex <= 1024))
                {                    
                    //clicked on a game object
                    var obj = UWTileMap.current_tilemap.LevelObjects[pitemindex];
                    var itemname = GameStrings.GetSimpleObjectNameUW(UWTileMap.current_tilemap.LevelObjects[pitemindex].item_id);
                    Debug.Print($"{pixel} , {pitemindex}, {itemname} Object position is x:{obj.xpos}, y:{obj.ypos}, z:{obj.zpos}, h:{obj.heading}");
                    if (SpellCasting.currentSpell == null)
                    {
                        InteractWithObjectCollider(index: obj.index, LeftClick: LeftClick);
                    }
                    else
                    {
                        SpellCasting.CastCurrentSpellOnRayCastTarget(
                                            index: pitemindex,
                                            objList: UWTileMap.current_tilemap.LevelObjects,
                                            WorldObject: true);
                    }
                }
                else
                {
                    uimanager.AddToMessageScroll(GameStrings.GetString(1, GameStrings.str_you_see_nothing_));
                }
            }
            else
            {
                //clicked on a tile. r8 = tileface, g8 = tilex, b8 = tiley
                var tileX = pixel.G8;
                var tileY = pixel.B8;
                if (UWTileMap.ValidTile(tileX, tileY))
                {
                    var tile = UWTileMap.current_tilemap.Tiles[tileX, tileY];
                    if (InteractionMode == InteractionModes.ModeLook)
                    {
                        LookAtTile(pixel.R8, tileX, tileY);//there needs to be a distance check to see if the player sees something or nothing. I think it should be based on the shading.
                    }
                    else if (InteractionMode == InteractionModes.ModeUse)
                    {
                        uimanager.AddToMessageScroll(GameStrings.GetString(1, GameStrings.str_you_cannot_use_that_));
                    }
                }
            }

            // return;
            // if (result != null)
            // {
            //     if (result.ContainsKey("collider") && result.ContainsKey("normal") && result.ContainsKey("position"))
            //     {
            //         var obj = (StaticBody3D)result["collider"];
            //         var normal = (Vector3)result["normal"];
            //         var hitCoordinateEnd = (Vector3)result["position"];
            //         var hitCoordinate = rayOrigin.Lerp(hitCoordinateEnd, 0.9f);
            //         Debug.Print(obj.Name);
            //         string[] vals = obj.Name.ToString().Split("_");

            //         switch (vals[0].ToUpper())
            //         {
            //             case "TILE":
            //             case "WALL":
            //                 {
            //                     if (SpellCasting.currentSpell != null)
            //                     {
            //                         if (SpellCasting.currentSpell.SpellMajorClass == 5)
            //                         {
            //                             SpellCasting.CastCurrentSpellOnRayCastTarget(
            //                                 index: 0,
            //                                 objList: null,
            //                                 WorldObject: true);//not enough room to cast
            //                             return;
            //                         }
            //                     }
            //                     switch (InteractionMode)
            //                     {
            //                         case InteractionModes.ModePickup:
            //                             {
            //                                 //interaction removed from here to support new drop/throw methods.
            //                                 break;
            //                             }
            //                         case InteractionModes.ModeLook:
            //                             {//Look at tile
            //                                 //int tileX = int.Parse(vals[1]); int tileY = int.Parse(vals[2]);
            //                                 //LookAtTile(normal, tileX, tileY);
            //                                 break;
            //                             }
            //                     }
            //                     break;
            //                 }
            //             case "CEILING":
            //                 {
            //                     if (SpellCasting.currentSpell != null)
            //                     {
            //                         if (SpellCasting.currentSpell.SpellMajorClass == 5)
            //                         {
            //                             SpellCasting.CastCurrentSpellOnRayCastTarget(
            //                                 index: 0,
            //                                 objList: null,
            //                                 WorldObject: true);//not enough room to cast
            //                             return;
            //                         }
            //                     }
            //                     switch (InteractionMode)
            //                     {
            //                         case InteractionModes.ModeLook:
            //                             {
            //                                 LookAtCeiling();
            //                                 break;
            //                             }
            //                     }
            //                     break;
            //                 }

            //             default: //check for regular collider with an obj.
            //                 {
            //                     if (int.TryParse(vals[0], out int index))
            //                     {
            //                         if (SpellCasting.currentSpell == null)
            //                         {
            //                             if (!(InteractionMode == InteractionModes.ModePickup && playerdat.ObjectInHand != -1))//temp to allow drop/throw below to work
            //                             {
            //                                 InteractWithObjectCollider(
            //                                     index: index, LeftClick: LeftClick);
            //                                 return;
            //                             }

            //                         }
            //                         else
            //                         {
            //                             SpellCasting.CastCurrentSpellOnRayCastTarget(
            //                                 index: index,
            //                                 objList: UWTileMap.current_tilemap.LevelObjects,
            //                                 WorldObject: true);
            //                         }
            //                     }
            //                 }
            //                 break;
            //         }
            //     }
            //     else
            //     {
            //         //along the ray
            //         if (SpellCasting.currentSpell != null)
            //         {
            //             //try can cast the current spell if class 5
            //             if (SpellCasting.currentSpell.SpellMajorClass == 5)
            //             {
            //                 SpellCasting.CastMagicProjectile(playerdat.playerObject, SpellCasting.currentSpell.SpellMinorClass);
            //                 return;
            //             }
            //         }
            //         else
            //         {
            //             //no match on the raycast. 
            //             //nothing found.
            //             switch (InteractionMode)
            //             {
            //                 case InteractionModes.ModeLook:
            //                     uimanager.AddToMessageScroll(GameStrings.GetString(1, GameStrings.str_you_see_nothing_));
            //                     break;
            //             }
            //         }
            //     }
            // }
            // else
            // {

            // }


            // //New methods that ignore the raycast
            // switch (InteractionMode)
            // {
            //     case InteractionModes.ModePickup:
            //         {
            //             if (playerdat.ObjectInHand != -1)
            //             {
            //                 //something is held. try and drop or throw it
            //                 var objToThrow = UWTileMap.current_tilemap.LevelObjects[playerdat.ObjectInHand];
            //                 var itemid = objToThrow.item_id;
            //                 //Remove weight from player
            //                 var ObjectMass = container.GetTotalMass(objToThrow, UWTileMap.current_tilemap.LevelObjects, false);
            //                 if (pickup.DropObjectByPlayer(objToThrow, true))
            //                 {
            //                     playerdat.ObjectInHand = -1;
            //                     instance.mousecursor.SetCursorToCursor();
            //                     pickup.DropSpecialCases(itemid);//primarily handle moonstones
            //                 }
            //             }
            //             break;
            //         }
            // }
        }

        /// <summary>
        /// DOS's colour for the encumbrance figure, into the gameplay palette.
        ///
        /// UW1 writes 0xE0 through its font colour global in UpdateWeightDisplay_ovr121_1827
        /// (UW.EXE 0x7B7FA, C4 1E D4 23 26 C6 07 E0). UW2 writes 0x88 in
        /// UpdateWeightCapacityOnScreen_ovr125_1935 (UW2.EXE 0x90518). The label had no
        /// colour at all and fell back to Godot's white. See issue #82.
        /// </summary>
        private static byte WeightCapacityColourIndex =>
            UWClass._RES == UWClass.GAME_UW2 ? (byte)0x88 : (byte)0xE0;

        public static void RefreshWeightDisplay()
        {
            // Called from playerdat inventory paths that also run headlessly.
            if (uimanager.instance == null) { return; }
            uimanager.instance.WeightCapacity.Text = (playerdat.WeightCapacity / 0xA).ToString();
            uimanager.instance.WeightCapacity.Set(
                "theme_override_colors/font_color",
                PaletteLoader.Palettes[0].ColorAtIndex(WeightCapacityColourIndex, false, false));
            Debug.Print($"player weight capacity is now {playerdat.WeightCapacity}");
        }


        /// <summary>
        /// Drops an object at the clicked on tile position.
        /// </summary>
        /// <param name="pos"></param>
        /// <param name="tileX"></param>
        /// <param name="tileY"></param>
        // private static void DropToTileAtPosition_OLD(Vector3 pos, int tileX, int tileY)
        // {
        //     Debug.Print("To Remove DropToTileAtPosition_OLD()");
        //     if (
        //         pickup.Drop_old(
        //         index: playerdat.ObjectInHand,
        //         objList: UWTileMap.current_tilemap.LevelObjects,
        //         dropPosition: pos,
        //         tileX: tileX, tileY: tileY)
        //     )
        //     {
        //         playerdat.ObjectInHand = -1;
        //         instance.mousecursor.SetCursorToCursor();
        //     }
        // }


        /// <summary>
        /// Handles looking at the ceiling
        /// </summary>
        private static void LookAtCeiling()
        {
            AddToMessageScroll(
                GameStrings.GetString(1, GameStrings.str_you_see_)
                +
                GameStrings.GetString(10, 511)
                );
        }


        /// <summary>
        /// Handles looking at a tile on a surface determined from the surface normal;
        /// </summary>
        /// <param name="normal"></param>
        /// <param name="tileX"></param>
        /// <param name="tileY"></param>
        private static void LookAtTile(int face, int tileX, int tileY)
        {
            AddToMessageScroll(
                GameStrings.GetString(1, GameStrings.str_you_see_)
                +
                TileInfo.GetTileSurfaceDescription(face, tileX, tileY));
        }

    }//end class
}//end namespace