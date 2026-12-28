using System.Diagnostics;

namespace Underworld
{
    public partial class ConversationVM : UWClass
    {
        public static void give_ptr_npc(uwObject talker)
        {
            var qty = at(at(stack + stackptr-1));
            var ObjectIndex = at(at(stack + stackptr-2));
            Debug.Print($"{qty} of {ObjectIndex}");
            if (_RES == GAME_UW2 && qty <= 0)
            {
                result_register = 0;
                return;
            }
            var itemcount = GetPlayerSelectedTradeItems(out int[] itemIds, out int[] itemIndices);

            for (int i=0; i<itemcount;i++)
            {
                if (ObjectIndex == itemIndices[i])
                {
                    if (itemIds[i] == 0)
                    {
                        result_register = 0;
                        return;
                    }
                    var tradeObject = UWTileMap.current_tilemap.LevelObjects[ObjectIndex];
                    if (_RES == GAME_UW2 && tradeObject.is_quant == 1 && tradeObject.link < 0x200 && tradeObject.link > qty)
                    {
                        var copyIndex = ObjectFreeLists.GetAvailableObjectSlot();
                        if (copyIndex == 0)
                        {
                            result_register = 0;
                            return;
                        }
                        var copy = UWTileMap.current_tilemap.LevelObjects[copyIndex];
                        for (int b = 0; b < 8; b++)
                        {
                            copy.DataBuffer[copy.PTR + b] = tradeObject.DataBuffer[tradeObject.PTR + b];
                        }
                        copy.link = (short)qty;
                        tradeObject.link = (short)(tradeObject.link - qty);
                        NpcInvAdd(talker, copy);
                    }
                    else
                    {
                        GiveItemIndexToNPC(talker, ObjectIndex);
                    }
                    result_register = 1;
                    return;
                }
            }

            if (ObjectIndex <= 0 || ObjectIndex >= playerdat.InventoryObjects.Length || playerdat.InventoryObjects[ObjectIndex] == null)
            {
                result_register = 0;
                return;
            }
            var ptrObject = playerdat.InventoryObjects[ObjectIndex];
            if (qty < 0 || ptrObject.is_quant == 0 || ptrObject.link >= 0x200)
            {
                qty = -1;
            }
            if (qty > 0 && ptrObject.link > 1 && qty < ptrObject.link)
            {
                var newIndex = playerdat.AddInventoryObjectToWorld(
                    objIndex: ObjectIndex,
                    updateUI: false,
                    RemoveNext: false,
                    DestroyInventoryObject: false);
                if (newIndex == 0)
                {
                    result_register = 0;
                    return;
                }
                var given = UWTileMap.current_tilemap.LevelObjects[newIndex];
                given.link = (short)qty;
                ptrObject.link = (short)(ptrObject.link - qty);
                playerdat.WeightCarried -= (short)(commonObjDat.mass(ptrObject.item_id) * qty);
                uimanager.RefreshWeightDisplay();
                NpcInvAdd(talker, given);
            }
            else
            {
                var newIndex = playerdat.AddInventoryObjectToWorld(
                    objIndex: ObjectIndex,
                    updateUI: false,
                    RemoveNext: false);
                if (newIndex == 0)
                {
                    result_register = 0;
                    return;
                }
                NpcInvAdd(talker, UWTileMap.current_tilemap.LevelObjects[newIndex]);
            }
            uimanager.UpdateInventoryDisplay();
            playerdat.PlayerStatusUpdate();
            result_register = 1;
        }

        static void NpcInvAdd(uwObject talker, uwObject obj, bool AddAtEnd = false)
        {
            var objList = UWTileMap.current_tilemap.LevelObjects;
            var coin = _RES == GAME_UW2 ? 0xA0 : 0xA1;
            // Bit 0x200 marks a special link, so larger totals need separate stacks.
            if (obj.item_id == coin && obj.is_quant == 1 && obj.link < 0x200)
            {
                var next = (int)talker.link;
                for (int guard = 0; next != 0 && guard < 1024; guard++)
                {
                    var other = objList[next];
                    if (other.item_id == obj.item_id && other.is_quant == 1 && other.link < 0x200 && obj.link + other.link < 0x200)
                    {
                        other.link = (short)(other.link + obj.link);
                        ObjectFreeLists.ReleaseFreeObject(obj);
                        return;
                    }
                    next = other.next;
                }
            }
            if (AddAtEnd && talker.link != 0)
            {
                var last = objList[talker.link];
                while (last.next != 0)
                {
                    last = objList[last.next];
                }
                obj.next = 0;
                last.next = obj.index;
                return;
            }
            obj.next = talker.link;
            talker.link = obj.index;
        }
    }//end class
}
