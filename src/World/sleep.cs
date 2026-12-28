using System.Diagnostics;

namespace Underworld
{
    /// <summary>
    /// For handling the bizarre dream logic of sleeping
    /// </summary>
    public class sleep : UWClass
    {

        static bool NearbyHostileAwareOfAvatar = false;
        static bool NearbyHostileFindsAvatar = false; //

        /// <summary>
        /// Handles the player going to sleep
        /// </summary>
        /// <param name="sleepmethod">0=no bedroll, 1=with bedroll, 2=In a bed, -2 Drunk with alcohol.</param>
        public static void Sleep(int sleepmethod)
        {
            var PlayerWillDie = false;
            var DidDream = true;

            if (sleepmethod >= 0)
            {
                if (((playerdat.TileState & 0x1B) == 0) && (motion.playerMotionParams.gravity_10_Z == 0))
                {
                    if ((_RES == GAME_UW2) && (playerdat.CurrentWorld == 8) && (playerdat.DreamingInVoid))
                    {//player has tried to sleep while sleeping in a void vision. end the void vision.
                        AwakenFromTheVoid();
                        return;
                    }
                    else
                    {
                        //test for nearby hostiles.
                        if (TestForNearByEnemies() || playerdat.IsFightingInPit)
                        {//Enemies nearby
                            uimanager.AddToMessageScroll(GameStrings.GetString(1, 0xE));
                            return;
                        }
                        else
                        {//no enemies.
                            if (_RES == GAME_UW2)
                            {
                                //choose the strings to display when going to sleep. depending how the player goes to sleep (making a camp, bedroll, using a bed, drunkeness a different string displays )
                                if (sleepmethod == 0 || sleepmethod > 2)
                                {
                                    uimanager.AddToMessageScroll(GameStrings.GetString(1, 0xF));//you make camp
                                }
                                else
                                {
                                    uimanager.AddToMessageScroll(GameStrings.GetString(1, sleepmethod + 0x15));//various strings relating to how you go to sleep
                                }
                            }
                            else
                            {
                                //uw1 
                                uimanager.AddToMessageScroll(GameStrings.GetString(1, 0xF)); // you make camp
                            }

                        }
                    }
                }
                else
                {//tilestate <> 0
                    uimanager.AddToMessageScroll(GameStrings.GetString(1, 0x14));
                    return;
                }
            }

            //ovr154_BCA
            //fade to black
            //pick music
            if (_RES == GAME_UW2)
            {
                //XMIMusic.ChangeTheme(XMIMusic.PickLevelThemeMusic(0));                
                XMIMusic.PickLevelThemeMusic(0);
            }
            else
            {
                XMIMusic.ChangeThemeMusic(0xD);
            }

            if (sleepmethod >= 0)
            {
                uimanager.AddToMessageScroll(GameStrings.GetString(1, 0x10));//you go to sleep           
            }

            //find and close doors while sleeping
            scd.FindAndCloseDoors(arg0_isPlayer: false);

            //TODO Cull objects.
            Debug.Print("TODO cull objects while sleeping");

            var si_hourstosleep = 2 + Rng.r.Next(5);

            playerdat.ActiveSpellEffectCount = 0;
            playerdat.shrooms = 0;

            playerdat.AdvanceTime(si_hourstosleep * 0xE10);

            if (_RES == GAME_UW2)
            {
                if (playerdat.CurrentWorld == 2) //killorn
                {
                    if ((playerdat.GetQuest(50) == 1) && (playerdat.GetQuest(54) != 0))//keep is crashing and has not yet crashed.
                    {
                        killorn.KilornIsCrashing(false);
                        damage.DamagePlayer(
                            basedamage: 0xFF,
                            damagetype: 0,
                            damagesource: 0);//kill the player for being dumb enough to fall asleep in a crashing keep.
                    }
                }
            }


            playerdat.UpdateLightStability(si_hourstosleep * 0x180);

            if (playerdat.play_poison > 0)
            {
                damage.DamagePlayer(
                    basedamage: ((playerdat.play_poison + 1) * playerdat.play_poison) >> 1,
                    damagetype: 0x10,
                    damagesource: 0);
                playerdat.play_poison = 0;
            }

            if (sleepmethod < 0)
            {
                //drunk-ass Avatar.
                SleepOnDamagingSurface();
                if (_RES == GAME_UW2 && playerdat.IsFightingInPit)
                {//Avatar fell asleep drunk during a duel!
                    damage.DamagePlayer(
                        basedamage: 0xFF,
                        damagetype: 0,
                        damagesource: 0);
                }
            }

            if (playerdat.play_hp == 0)
            {
                return;//player has died. Handle their death on the next update()
            }
            else
            {
                if (NPCsHuntForSleepingPlayer())
                {//sleep has been interrupted
                    SleepInterupted();
                }
                else
                {
                    Debug.Print("Add calm function here");
                    uwObject.ResetMobileObjects();
                    a_create_object_trap.FindAndRunCreateObjectTraps(isPlayer: false);

                    si_hourstosleep = 7 + Rng.r.Next(4) - si_hourstosleep;
                    if (playerdat.play_hp < 0xA)
                    {
                        si_hourstosleep = si_hourstosleep + 1 + Rng.r.Next(2);
                    }
                    playerdat.AdvanceTime(si_hourstosleep * 0xE10);
                    playerdat.UpdateLightStability(si_hourstosleep * 0xB4);

                    int foodregenfactor_var2;
                    if ((playerdat.play_hunger < 0x40) || (sleepmethod <= 0))
                    {
                        foodregenfactor_var2 = 0;
                    }
                    else
                    {
                        foodregenfactor_var2 = 1;
                    }

                    var fatigueregenfactor_var4 = 2 + (playerdat.play_fatigue / 2);
                    if (fatigueregenfactor_var4 > 5)
                    {
                        fatigueregenfactor_var4 = 5;
                    }
                    playerdat.play_fatigue = 0;
                    if (playerdat.play_hunger == 0)
                    {//you are starving
                        uimanager.AddToMessageScroll(GameStrings.GetString(1, 0x11));
                        damage.DamagePlayer(
                            basedamage: 2,
                            damagetype: 0,
                            damagesource: 0);
                    }
                    else
                    {
                        var regen = fatigueregenfactor_var4 * foodregenfactor_var2;
                        playerdat.HPRegenerationChange(regen);
                        playerdat.ManaRegenChange(-6);
                        playerdat.ManaRegenChange(((fatigueregenfactor_var4 + 1) * foodregenfactor_var2) + fatigueregenfactor_var4 - 1);
                    }

                    playerdat.ChangeHunger(-2 - Rng.r.Next(0x1F));
                    UpdateIntoxication();

                    if (playerdat.play_hp == 0 && sleepmethod >= 0)
                    {
                        playerdat.play_hp = 1;//keep player alive
                        PlayerWillDie = true;
                    }

                    if (sleepmethod >= 0)
                    {
                        DidDream = !Dreams(sleepfactor: foodregenfactor_var2);
                    }
                    else
                    {
                        uimanager.FlashColour(1, uimanager.Cuts3DWin, 0.5f);
                        uimanager.AddToMessageScroll(GameStrings.GetString(1, 0x13 - foodregenfactor_var2));
                    }
                    if (PlayerWillDie)
                    {
                        PlayerWillDie = false;
                        playerdat.play_hp = 0;
                    }
                }


                playerdat.PlayerStatusUpdate();
                //Cancel all motion.

            }

        }//end sleep

        private static void SleepInterupted()
        {
            byte fatigueLoss = _RES == GAME_UW2 ? (byte)0x18 : (byte)0x20;
            if (playerdat.play_fatigue <= fatigueLoss)
            {
                playerdat.play_fatigue = 0;
            }
            else
            {
                playerdat.play_fatigue -= fatigueLoss;
            }
            uimanager.AddToMessageScroll(GameStrings.GetString(1, 0x15));//your sleep is interrupted
            playerdat.ChangeHunger(-12 - Rng.r.Next(16));
            UpdateIntoxication();
        }

        private static void UpdateIntoxication()
        {
            if (playerdat.intoxication >= 0x10)
            {
                playerdat.intoxication -= 0x10;
            }
            else
            {
                playerdat.intoxication = 0;
            }
        }

        public static void AwakenFromTheVoid()
        {
            Debug.Print("Awaken from a dream in the void.");
            playerdat.play_hp = playerdat.max_hp;
            playerdat.play_mana = playerdat.max_mana;

            XMIMusic.ChangeThemeMusic(0xA);

            playerdat.DreamingInVoid = false;
            playerdat.DreamPlantCounter = 0;

            Teleportation.Teleport(
                character: 0, tileX:
                playerdat.DreamTileX, tileY: playerdat.DreamTileY,
                newLevel: playerdat.DreamDungeon,
                HeadingHeightFlag: playerdat.DreamHeading);

            uimanager.AddToMessageScroll(GameStrings.GetString(1, 0x19));
        }

        /// <summary>
        /// Checks a range of tiles around the player and tries to see if there are hostile npcs who are aware of the player.
        /// </summary>
        /// <returns></returns>
        static bool TestForNearByEnemies()
        {

            NearbyHostileAwareOfAvatar = false;
            CallBacks.RunCodeOnTargetsAroundObject(
                methodToCall: TestForHostileNPCAwareOfPlayer,
                CentreObject: 1,
                rngProbablity: 0x7F,
                targetType: 0,
                distanceFromObject: 0,
                tileRadius: 2);

            return NearbyHostileAwareOfAvatar;
        }

        public static bool TestForHostileNPCAwareOfPlayer(int x, int y, uwObject obj, TileInfo tile, int srcIndex)
        {
            if (obj != playerdat.playerObject)
            {
                if (obj.npc_goal != 5)
                {
                    if (obj.npc_goal != 4)
                    {
                        if (obj.npc_goal != 9)
                        {
                            return false;
                        }
                    }
                }
                if (obj.UnkBit_0x19_0_likelyincombat != 0)
                {
                    NearbyHostileAwareOfAvatar = true;
                }
            }
            return false;
        }


        static void SleepOnDamagingSurface()
        {
            Debug.Print("Test to see if Dumbass Avatar fell asleep drunk in a dangerous situation and if so Apply damage");
            if ((playerdat.TileState & 0x3) != 0)
            {//player is drowning
                damage.DamageObject(
                    objToDamage: playerdat.playerObject,
                    basedamage: 0xFF,
                    damagetype: 0,
                    objList: UWTileMap.current_tilemap.LevelObjects,
                    WorldObject: true,
                    damagesource: 0);
            }
            playerdat.PlayerStatusUpdate();
            motion.RunPlayerMotions();
            if ((playerdat.TileState & 0x8) != 0)
            {//in the air
                if ((playerdat.MagicalMotionAbilities & 0x16) == 0)
                {
                    //when not subject to slowfall, levitate or flying
                    damage.DamageObject(
                        objToDamage: playerdat.playerObject,
                        basedamage: 0xC + (Rng.r.Next(6) * 0xA),
                        damagetype: 0x10,
                        objList: UWTileMap.current_tilemap.LevelObjects,
                        WorldObject: true,
                        damagesource: 0);
                }
            }

            if ((playerdat.TileState & 0x3) != 0)
            {
                //lava
                damage.DamageObject(
                    objToDamage: playerdat.playerObject,
                    basedamage: 0xFF,
                    damagetype: 0x0,
                    objList: UWTileMap.current_tilemap.LevelObjects,
                    WorldObject: true,
                    damagesource: 0);
            }
        }

        /// <summary>
        /// Update/Simulate movement of NPCs while asleep and test if any of them have detected the player to initiate an ambush
        /// </summary>
        /// <returns></returns>
        static bool NPCsHuntForSleepingPlayer()
        {
            NearbyHostileFindsAvatar = false;
            CallBacks.RunCodeOnTargetsAroundObject(
                methodToCall: NpcHuntsSleepingPlayer,
                CentreObject: 1,
                rngProbablity: 0,
                targetType: 0,
                distanceFromObject: 0,
                tileRadius: 8);
            return NearbyHostileFindsAvatar;
        }

        /// <summary>
        /// Checks if NPC is in movement range of player, and if hostile move to attack.
        /// </summary>
        /// <param name="x"></param>
        /// <param name="y"></param>
        /// <param name="obj"></param>
        /// <param name="tile"></param>
        /// <param name="srcIndex"></param>
        /// <returns></returns>
        public static bool NpcHuntsSleepingPlayer(int x, int y, uwObject obj, TileInfo tile, int srcIndex)
        {
            if (obj.index != 1)
            {
                if (obj.npc_attitude == 0)
                {
                    if (Rng.r.Next(2) == 1)
                    {
                        //50:50 chance
                        var distance = ((obj.tileX - playerdat.playerObject.tileX) * (obj.tileX - playerdat.playerObject.tileX)) + ((obj.tileY - playerdat.playerObject.tileY) * (obj.tileY - playerdat.playerObject.tileY));
                        if ((critterObjectDat.TravelRange(obj.item_id) * critterObjectDat.TravelRange(obj.item_id)) * 3 >= distance)
                        {
                            if (Pathfind.PathFindBetweenTiles(critter: obj, currTileX_arg0: obj.tileX, currTileY_arg2: obj.tileY, CurrFloorHeight_arg4: obj.zpos, TargetTileX_arg6: playerdat.playerObject.tileX, TargetTileY_arg8: playerdat.playerObject.tileY, TargetFloorHeight_argA: playerdat.playerObject.zpos, LikelyRangeArgC: 0))
                            {
                                if (Pathfind.MaybePathIndexOrLength_dseg_67d6_225A >= 2)
                                {
                                    var varb = 0;
                                    //ovr107_9D4
                                    while (varb < Pathfind.MaybePathIndexOrLength_dseg_67d6_225A)
                                    {
                                        //ovr107_8B0
                                        var path = FinalPath56.finalpath[varb];
                                        var pathtile = UWTileMap.current_tilemap.Tiles[path.X0, path.Y1];

                                        //search along the path for any ward traps. (this is vanilla behaviour but it does not check for traps like the flam rune?)
                                        var next = pathtile.indexObjectList;
                                        while (next != 0)
                                        {
                                            var nextobj = UWTileMap.current_tilemap.LevelObjects[next];
                                            next = nextobj.next; //get next now in case it triggers.

                                            if ((nextobj.IsTrigger) && (nextobj.link != 0))
                                            {
                                                var linked = UWTileMap.current_tilemap.LevelObjects[nextobj.link];
                                                if (linked.item_id == 0x189) //ward trap
                                                {
                                                    trap.ActivateTrap(character: obj.index, trapObj: linked, ObjectUsed: null, triggerX: path.X0, triggerY: path.Y1, objList: UWTileMap.current_tilemap.LevelObjects);
                                                }
                                            }
                                        }
                                        varb++;
                                    }
                                    //ovr107_9E0
                                    //get the path of the 2nd last tile
                                    var lastpath = FinalPath56.finalpath[Pathfind.MaybePathIndexOrLength_dseg_67d6_225A - 1];
                                    //var lasttile = UWTileMap.current_tilemap.Tiles[lastpath.X0, lastpath.Y1];

                                    if (npc.moveNPCToTile(obj, lastpath.X0, lastpath.Y1))
                                    {
                                        npc.SetNPCTargetDestination(obj, playerdat.playerObject.tileX, playerdat.playerObject.tileY, playerdat.playerObject.zpos);
                                        NearbyHostileFindsAvatar = true;
                                        return true;
                                    }
                                }
                            }
                        }
                    }
                }
            }
            return false;
        }


        static bool Dreams(int sleepfactor)
        {

            if (_RES == GAME_UW2)
            {
                return DreamsUW2(sleepfactor);
            }
            else
            {
                return DreamsUW1(sleepfactor);
            }
        }


        /// <summary>
        /// Handles dreaming of Garamon.
        /// </summary>
        /// <param name="sleepfactor"></param>
        /// <returns></returns>
        static bool DreamsUW1(int sleepfactor)
        {
            var FoundStageVar2 = -1;

            var si_quest = playerdat.GetQuest(37);

            if ((si_quest & 1) == 1)
            {
                if (
                    (playerdat.dungeon_level > 1)
                    && ((si_quest & 2) != 2)
                    )
                {
                    FoundStageVar2 = 1;
                }
                else
                {
                    if ((si_quest & 4) == 4)
                    {
                        FoundStageVar2 = 2;
                    }
                    else
                    {
                        if ((si_quest & 8) == 8)
                        {
                            FoundStageVar2 = 3;
                        }
                    }
                }
            }
            else
            {
                FoundStageVar2 = 0;
            }

            if (FoundStageVar2 == 0)
            {
                if (Rng.r.Next(4 + (sleepfactor << 2)) == 0)
                {
                    FoundStageVar2 = 4 + Rng.r.Next(6);
                    if (((1 << FoundStageVar2) & si_quest) != 0)
                    {
                        FoundStageVar2 = -1;
                    }
                }
            }

            if ((FoundStageVar2 >= 0) && !playerdat.IsGaramonBuried)
            {
                Debug.Print($"play cutscene {0x18 + FoundStageVar2}");
                cutsplayer.PlayCutscene(0x18 + FoundStageVar2, null);
                playerdat.SetQuest(37, playerdat.GetQuest(37) ^ (1 << FoundStageVar2));
                uimanager.AddToMessageScroll(GameStrings.GetString(1, 0x13 - sleepfactor));
                return true;
            }
            else
            {//no more dreams.
                uimanager.FlashColour(1, uimanager.Cuts3DWin, 2f);
                uimanager.AddToMessageScroll(GameStrings.GetString(1, 0x13 - sleepfactor));
                return false;
            }

        }


        /// <summary>
        /// Checks if a dream should play. Based on XClock and player sleeping while not famished or drunk.
        /// </summary>
        /// <param name="sleepfactor"></param>
        /// <returns></returns>
        static bool DreamsUW2(int sleepfactor)
        {
            int[] DreamXClocks = new int[] { 4, 6, 0xA, 0xE };
            if (playerdat.DreamPlantCounter > 0)
            {
                uimanager.AddToMessageScroll(GameStrings.GetString(1, 0x18));// your dreams are vivid
                playerdat.SetQuest(48, 1);
                Debug.Print("Do a void Dream");
                DreamOfTheVoid();
                return false;
            }
            else
            {
                var si_dreamflags = playerdat.GetQuest(145);
                var xclock = playerdat.GetXClock(1);
                var FoundStageVar2 = -1;
                for (int counter_var4 = 0; counter_var4 < 4; counter_var4++)
                {
                    if (xclock >= DreamXClocks[counter_var4])
                    {
                        // A set bit marks a dream already seen.
                        if ((si_dreamflags & (1 << counter_var4)) == 0)
                        {
                            FoundStageVar2 = counter_var4;
                        }
                    }
                }
                if (FoundStageVar2 < 0)
                {
                    if (Rng.r.Next(4 + (sleepfactor << 2)) == 0 && playerdat.DreamPlantCounter == 0)
                    {
                        FoundStageVar2 = 4 + Rng.r.Next(3); //try and pic a random dream.
                        if (((1 << FoundStageVar2) & si_dreamflags) != 0)
                        {
                            FoundStageVar2 = -1;
                        }
                    }
                }

                if (FoundStageVar2 < 0)
                {
                    //wait in sleep
                    uimanager.FlashColour(1, uimanager.Cuts3DWin, 2f);
                    uimanager.AddToMessageScroll(GameStrings.GetString(1, 0x13 - sleepfactor));//rested or uneasy message
                    return false;
                }
                else
                {
                    //Debug.Print($"play cutscene {0x18+FoundStageVar2}");
                    cutsplayer.PlayCutscene(0x18 + FoundStageVar2, null);
                    playerdat.SetQuest(145, playerdat.GetQuest(145) ^ (1 << FoundStageVar2));  //XOR the new value in.
                    uimanager.AddToMessageScroll(GameStrings.GetString(1, 0x13 - sleepfactor));//rested or uneasy message
                    return true;
                }
            }
        }

        /// <summary>
        /// Handles dreaming of the ethereal void.
        /// </summary>
        public static void DreamOfTheVoid()
        {
            int[] DestX = new int[] { 0x20, 0x19, 0x26, 0x20, 0x28, 0x30 };
            int[] DestY = new int[] { 0x1C, 0xD, 0x20, 0xE, 0x20, 0xA };
            var durationOfDream = (Rng.r.Next(4) + 2) & 0x7;
            playerdat.DreamPlantCounter = durationOfDream;
            playerdat.DreamingInVoid = true;
            playerdat.DreamTileX = playerdat.playerObject.tileX;
            playerdat.DreamTileY = playerdat.playerObject.tileY;
            playerdat.DreamHeading = playerdat.heading_major;
            playerdat.DreamDungeon = playerdat.dungeon_level;

            //Pick a random destination in the void
            var si = Rng.r.Next(8) & 0x7;

            if (si > 4)
            {
                si = 0;
            }
            var dreamX = DestX[si];
            var dreamY = DestY[si];
            if (si == 0)
            {
                dreamX = dreamX + Rng.r.Next(2);
            }

            Teleportation.Teleport(
                character: 0,
                tileX: dreamX,
                tileY: dreamY,
                newLevel: 0x45,
                HeadingHeightFlag: 0);

        }
    }//end class
}//end namespace