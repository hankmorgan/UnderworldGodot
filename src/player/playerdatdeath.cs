using System;

namespace Underworld
{
    //for handling loop updates for the player.
    public partial class playerdat : Loader
    {
        //public static bool PlayerInDeathMode;
        /// <summary>
        /// Handles player death.
        /// </summary>
        static void PlayerDeath()
        {
            SpellCasting.ClearObjectSpellWait();
            // if (PlayerInDeathMode)
            // {
            //     return;
            // }
            // PlayerInDeathMode = true;
            playerdat.play_drawn = 0;

            if (_RES == GAME_UW2)
            {
                PlayerDeathUW2();
            }
            else
            {
                //uw1
                PlayerDeathUW1();
            }
        }


        /// <summary>
        /// if silver tree planted. do the tree animation. 
        /// respawn at tree level via a delegate function.        
        /// otherwise return to main menu and Start death animation.
        /// </summary>
        private static void PlayerDeathUW1()
        {
            if (SilverTreeDungeon != 0)
            {
                //resurrect at silver tree
                uimanager.EnableDisable(uimanager.instance.uwviewport,false); 
                cutsplayer.PlayCutscene(CutsceneNo: 0x102, callBackMethod: ResurrectAtSilverTree, useSingleRedChannel: true);
            }
            else
            {
                //die fully with cutscene.
                uimanager.EnableDisable(uimanager.instance.uwviewport,false); 
                cutsplayer.PlayCutscene(CutsceneNo: 0x103, callBackMethod: uimanager.ReturnToMainMenu, useSingleRedChannel: true);
            }
        }

        public static void ResurrectAtSilverTree()
        {
            uimanager.EnableDisable(uimanager.instance.uwviewport,true); 
            ChangeExperience(-(Exp >> 3));//uw1 SKILLS.C:832
            ResurrectionEffects();
            Teleportation.CodeToRunOnTeleport = TeleportToSilverTree;
            Teleportation.Teleport(
                character: 0,
                tileX: 32, tileY: 32,
                newLevel: SilverTreeDungeon,
                HeadingHeightFlag: 0);
        }

        private static bool PlayerDeathUW2()
        {
            //If in Britannia.
            //Check if was killed by a castle inhabitant.get sent to jail. otherwise die.
            //else If in other dimension.
            //Check if dreaming in void. then so wake up where you were sleeping
            //If dueling in the pits then lose duel
            //respawn in gem room.
            if (dungeon_level == 1)
            {
                //playerObject.ProjectileSourceID = 235;  // for testing against LB
                //Check if was killed by an ally
                if (playerObject.ProjectileSourceID != 0)
                {
                    var killer = UWTileMap.current_tilemap.LevelObjects[playerObject.ProjectileSourceID];
                    if (killer != null)
                    {   //was avatar killed by a castle inhabitant or Syria or a castle guard.
                        if (
                            ((killer.npc_whoami >= 0x81) && (killer.npc_whoami < 0x8F))
                            ||
                            (killer.npc_whoami == 0xA8)
                            ||
                            (killer.npc_whoami == 0x95)
                            )
                        {
                            if (killer.UnkBit_0XA_Bit7 == 0)
                            {
                                ResurrectionEffects();
                                //send to jail
                                Teleportation.CodeToRunOnTeleport = GoToJail;
                                Teleportation.Teleport(
                                    character: 0,
                                    tileX: 42, tileY: 38,
                                    newLevel: 1,
                                    HeadingHeightFlag: 0);
                                return false;
                            }
                        }
                    }
                }

            }

            if (DreamingInVoid)
            {
                //check if died while dreaming
                sleep.AwakenFromTheVoid();
                return false;
            }

            if (CurrentWorld != 0)
            {
                //respawn in the gem chamber                        
                if (IsFightingInPit)
                {
                    SetQuest(129, 0);//arena win record
                    SetQuest(133, 0);//jospur debt
                                     //clear fighters
                    for (int i = 0; i < 5; i++)
                    {
                        SetPitFighter(i, 0);//clear opponents.
                    }
                    IsFightingInPit = false;
                }
                ResurrectionEffects();
                Teleportation.CodeToRunOnTeleport = ResurrectAtBlackrockGem;
                Teleportation.Teleport(
                    character: 0,
                    tileX: 28, tileY: 37,
                    newLevel: 5,
                    HeadingHeightFlag: 0);
            }
            else
            {
                //die fully with cutscene.
                uimanager.EnableDisable(uimanager.instance.uwviewport,false); 
                cutsplayer.PlayCutscene(0x103, uimanager.ReturnToMainMenu);
            }

            return true;
        }




        /// <summary>
        /// In UW1 finds the silver tree on a level and jumps to it's location, heals the player. Runs as a teleport callback
        /// </summary>
        static void TeleportToSilverTree()
        {
            Teleportation.CodeToRunOnTeleport = null;
            play_hp = max_hp;
            //PlayerInDeathMode = false;
            var tree = objectsearch.FindMatchInFullObjectList(7, 0, 0xA, UWTileMap.current_tilemap.LevelObjects);
            if (tree != null)
            {
                if (UWTileMap.ValidTile(tree.tileX, tree.tileY))
                {
                    Teleportation.Teleport(
                        character: 0,
                        tileX: tree.tileX, tileY: tree.tileY,
                        newLevel: 0, HeadingHeightFlag: 0);
                }
            }
        }


        /// <summary>
        /// Avatar will respawn at the black rock if they die in another world
        /// </summary>
        static void ResurrectAtBlackrockGem()
        {
            ChangeExperience(-Exp / 9);
            Teleportation.CodeToRunOnTeleport = null;
            play_hp = max_hp;
            //PlayerInDeathMode = false;
            uimanager.AddToMessageScroll(GameStrings.GetString(1, 0x169));
        }

        /// <summary>
        /// Avatar goes to jail if killed while fighting the inhabitents of the castle.
        /// (if this happens before talking to LB the game will leave the avatar permanently in jail), 
        /// otherwise Lord British will teleport in to free the avatar
        /// </summary>
        static void GoToJail()
        {
            Teleportation.CodeToRunOnTeleport = null;
            play_hp = STR;//uw2 WORLDEV.C:2289
            ChangeExperience(-Exp / 9);//loss of exp
            //PlayerInDeathMode = false;
            playerdat.playerObject.npc_animation = 1;
            XMIMusic.ChangeThemeMusic(0xA);//play depressed theme
            
            //make humans friendly, set quests, run a trap, advance the clock and move LB to the prison to release you.
            uwObject.ResetMobileObjects();
            
            var newtime = (ClockValue / 0x3C00) % 20;
            newtime = Math.Abs(0x28 - newtime);
            newtime = newtime * 0x3C;
            newtime = newtime - (Rng.r.Next(0x5A) + 0x3C);//uw2 WORLDEV.C:2295
            AdvanceTime(newtime);
            
            CallBacks.RunCodeOnRace(npc.set_attitude_by_array, 0x1C, new int[] { 2 }, true);
            CallBacks.RunCodeOnRace(npc.set_goal_and_target_by_array, 0x1C, new int[] { 0, 1 }, true); // goal=1, gtarg=0
            
            SetQuest(112, 1);//avatar has been fighting.
            
            //uimanager.AddToMessageScroll(GameStrings.GetString(9, 4));//you awaken in jail message is printed by a text_string trap

            //Find LB and move him to outside the jail doorway.
            uwObject LBritish = null;
            for (int i = 1; i < 256; i++)
            {//find lord british
                LBritish = UWTileMap.current_tilemap.LevelObjects[i];
                if (LBritish.npc_whoami == 0x8E)
                {
                    break;
                }
                LBritish = null;
            }
            if (LBritish != null)
            {
                npc.moveNPCToTile(critter: LBritish, destTileX: 40, destTileY: 35); //vanilla is 42,34
                LBritish.quality = 40; //0x28;
                LBritish.owner = 38; //0x27;
                LBritish.npc_goal = 1;
            }

            trigger.TriggerTrapInTile(39, 37);

            //put weapons away.
            playerdat.PutWeaponAway();

            //Close doors in tile 0x2A, 0x26
            var tile = UWTileMap.current_tilemap.Tiles[0x2A, 0x26];
            var doorObj = objectsearch.FindMatchInTile(tileX: 0x2A, tileY: 0x26, majorclass: 5, minorclass: 0, classindex: -1);
            if (doorObj != null)
            {
                if (doorObj.classindex > 0x8)
                {
                    door.CloseDoor(doorObj);    
                }                
            }
        }



        /// <summary>
        /// Processes standard character changes when resurrected.
        /// </summary>
        static void ResurrectionEffects()
        {
            ResurrectionHPRestoration();
            ResurrectionManaRestoration();
            play_poison = 0;
            ActiveSpellEffectCount = 0;

            //IN UW2 a blood stain should be spawned at where the player has died.
            if (_RES == GAME_UW2)
            {
                var bloodstain = UWTileMap.current_tilemap.LevelObjects[ObjectCreator.PrepareNewObject(0xDF)];
                bloodstain.tileX = playerObject.tileX; bloodstain.tileY= playerObject.tileY;
                bloodstain.xpos = playerObject.xpos; 
                bloodstain.ypos= playerObject.ypos;
                var tile = UWTileMap.current_tilemap.Tiles[playerObject.tileX, playerObject.tileY];
                bloodstain.zpos = (short)(tile.floorHeight<<3);
                ObjectCreator.RenderObject(bloodstain, UWTileMap.current_tilemap);                
            }
            AutomapEnabled = true;
        }

        /// <summary>
        /// Restores an amount of HP on resurrection
        /// </summary>
        static void ResurrectionHPRestoration()
        {
            if (max_hp > 8)
            {
                play_hp = max_hp - 2 - Rng.r.Next(3);
            }
            else
            {
                play_hp = max_hp;
            }
        }

        static void ResurrectionManaRestoration()
        {
            if (max_mana > 8)
            {
                play_mana = max_mana - (2 + max_mana/8);
            }
            else
            {
                play_mana = max_mana;
            }
        }

    }//end class
}//end namespace