namespace Underworld
{
    public partial class playerdat : Loader
    {
        public static uwObject playerObject
        {
            get
            {
                if(UWTileMap.current_tilemap ==null)
                {
                    //return the local copy in pdat
                    return new uwObject
                        {
                                //isInventory = false,
                                IsStatic = false,
                                index = 1,
                                PTR = PlayerObjectStoragePTR,
                                DataBuffer = pdat
                        };
                }
                else
                {//return the tilemap version of the object.
                    return UWTileMap.current_tilemap.LevelObjects[1];
                }                
            }
        }

        /// <summary>
        /// place where player object data is copied to in the save file.
        /// </summary>
        public static int PlayerObjectStoragePTR
        {
            get
            {
                if (_RES==GAME_UW2)
                {
                    return 0x380;
                }
                else
                {
                    return 0xD5;
                }
            }
        }
        /// <summary>
        /// Remove Player from tile and add in new one
        /// </summary>
        /// <param name="newTileX"></param>
        /// <param name="newTileY"></param>
        public static void PlacePlayerInTile(int newTileX, int newTileY, int previousTileX = -1, int previousTileY = -1, int enterZ = -1)
        {   
            if (UWTileMap.ValidTile(previousTileX, previousTileY))
            {
                //take the player object out of the previous tile
                var tile = UWTileMap.current_tilemap.Tiles[previousTileX, previousTileY];
                ObjectRemover_OLD.RemoveObjectFromLinkedList(tile.indexObjectList, 1, UWTileMap.current_tilemap.LevelObjects, tile.Ptr + 2);
                if (_RES == GAME_UW2)
                {
                    trigger.RunPressureEnterExitTriggersInTile(
                        triggeringObject: playerObject,
                        tile: tile,
                        ZParam: motion.playerMotionParams.z_4 >> 3,
                        triggerType: (int)triggerObjectDat.triggertypes.EXIT);
                }
            }
            if (UWTileMap.ValidTile(newTileX, newTileY))
            {
                var tile = UWTileMap.current_tilemap.Tiles[newTileX, newTileY];
                var obj = UWTileMap.current_tilemap.LevelObjects[1];//the player object.
                // Unlink slot 1 (player) from this tile's chain if it appears anywhere
                // in it — otherwise inserting at head again creates a cycle. On restore
                // from a save written while the player was in this tile, slot 1 may be:
                //   - at the head (player last placed),
                //   - mid-chain (NPCs moved into the tile after the player was placed),
                //   - absent (player arrived from elsewhere).
                // RemoveObjectFromLinkedList handles all three cases; for "absent" it
                // walks the chain to 0 and returns false, leaving the chain intact.
                ObjectRemover_OLD.RemoveObjectFromLinkedList(listhead: tile.indexObjectList, toRemove: 1, objlist: UWTileMap.current_tilemap.LevelObjects, OffsetToListHeadConnection: tile.Ptr + 2);
                obj.next = tile.indexObjectList;
                tile.indexObjectList = 1;//insert into the tile object list so it can be subject to collisions.
                obj.tileX = newTileX; obj.tileY = newTileY;
                if (_RES == GAME_UW2)
                {
                    if (enterZ != -1)
                    {
                        obj.zpos = (short)enterZ;
                    }
                    trigger.RunPressureEnterExitTriggersInTile(
                        triggeringObject: playerObject,
                        tile: tile,
                        ZParam: (enterZ == -1) ? motion.playerMotionParams.z_4 >> 3 : enterZ,
                        triggerType: (int)triggerObjectDat.triggertypes.ENTER);
                }
            }

            //TODO update lighting

        }
    }//end class
}//end namespace