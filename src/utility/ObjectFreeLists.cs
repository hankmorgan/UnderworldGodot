using System.Diagnostics;

namespace Underworld
{
    /// <summary>
    /// Class for managing the object free lists
    /// </summary>
    public class ObjectFreeLists : UWClass
    {
        public enum ObjectListType
        {
            StaticList = 0,
            MobileList = 1
        };

        /// <summary>
        /// Gets an object slot that can be allocated for a new object
        /// </summary>
        /// <param name="WhichList"></param>
        /// <returns></returns>
        public static int GetAvailableObjectSlot(ObjectListType WhichList = ObjectListType.StaticList)
        {
            //look up object free list
            switch (WhichList)
            {
                case ObjectListType.StaticList:
                    //Take the object at the top of the list, then move PTR down.
                    if (UWTileMap.current_tilemap.StaticFreeListPtr < 0)
                    {
                        ObjectRemover.GarbageCollect(3, 10);
                        if (UWTileMap.current_tilemap.StaticFreeListPtr < 0)
                        {
                            return 0;
                        }
                    }
                    var staticslot = UWTileMap.current_tilemap.StaticFreeListObject;
                    UWTileMap.current_tilemap.StaticFreeListPtr--;
                    //Debug.Print($"Allocating Static {staticslot} Pointer decremented to {UWTileMap.current_tilemap.StaticFreeListPtr}");
                    return staticslot;
                case ObjectListType.MobileList:
                    if (UWTileMap.current_tilemap.MobileFreeListPtr < 0)
                    {
                        ObjectRemover.GarbageCollect(3, 5);
                        if (UWTileMap.current_tilemap.MobileFreeListPtr < 0)
                        {
                            return 0;
                        }
                    }
                    var newslot = UWTileMap.current_tilemap.MobileFreeListObject;
                    UWTileMap.current_tilemap.MobileFreeListPtr--;
                    //Debug.Print($"Allocating Mobile {newslot} Pointer decremented to {UWTileMap.current_tilemap.MobileFreeListPtr}");
                    //add to the active mobiles list
                    UWTileMap.current_tilemap.SetActiveMobileAtIndex(UWTileMap.current_tilemap.NoOfActiveMobiles, newslot);
                    UWTileMap.current_tilemap.NoOfActiveMobiles++;
                    return newslot;

            }
            return 0;
        }

        /// <summary>
        /// Removes object from the game world and allocates free ptrs Does not update object chains
        /// </summary>
        /// <param name="obj"></param>
        public static void ReleaseFreeObject(uwObject obj)
        {
            //remove from world
            if (obj.index < 256)
            {//mobile
                UWTileMap.current_tilemap.MobileFreeListPtr++;
                UWTileMap.current_tilemap.MobileFreeListObject = obj.index;
                Debug.Print($"Freeing Mobile {obj.index} Pointer incremented to {UWTileMap.current_tilemap.MobileFreeListPtr}");
                for (int i = 0; i < UWTileMap.current_tilemap.NoOfActiveMobiles; i++)
                {
                    var atSlot = UWTileMap.current_tilemap.GetActiveMobileAtIndex(i);
                    if (atSlot == obj.index)
                    {
                        UWTileMap.current_tilemap.NoOfActiveMobiles--;
                        if (i < UWTileMap.current_tilemap.NoOfActiveMobiles)
                        {
                            var atEnd = UWTileMap.current_tilemap.GetActiveMobileAtIndex(UWTileMap.current_tilemap.NoOfActiveMobiles);
                            //shift down the object at the end of this list
                            UWTileMap.current_tilemap.SetActiveMobileAtIndex(i, atEnd);
                        }
                        break;
                    }
                }
            }
            else
            {//static
                UWTileMap.current_tilemap.StaticFreeListPtr++;
                UWTileMap.current_tilemap.StaticFreeListObject = obj.index;
                Debug.Print($"Freeing Static {obj.index} {obj.a_name} Pointer incremented to {UWTileMap.current_tilemap.StaticFreeListPtr}");
            }

            if (obj.instance != null)
            {
                if (obj.instance.uwnode != null)
                {
                    obj.instance.uwnode.QueueFree();
                }
                obj.instance = null;
            }
            obj.item_id = 0;//set to default
                            // obj.link = 0; obj.next = 0; //force remove from chains. Full updates to chains should have been done before calling this function
            obj.tileX = 99; obj.tileY = 99;
        }


    }
}
