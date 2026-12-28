namespace Underworld
{
    public partial class ConversationVM : UWClass
    {
        public static void give_to_npc(uwObject talker)
        {
            var CountItems_arg1 = GetConvoStackValueAtPtr(stack + stackptr - 2);
            var ItemIndicesToGive_Array = at(stack + stackptr - 1);

            //Get the player inventory
            var itemcount = GetPlayerSelectedTradeItems(out int[] itemIds, out int[] itemIndices);
            if (itemcount < CountItems_arg1)
            {
                result_register = 0;
                return;
            }
            var used = new bool[itemcount];
            for (int s = 0; s < CountItems_arg1; s++)
            {
                var itemIndexToFind = at(ItemIndicesToGive_Array + s);
                bool itemFound = false;
                for (int i = 0; i < itemcount && !itemFound; i++)
                {
                    if (itemIndices[i] == itemIndexToFind && !used[i])
                    {
                        used[i] = true;
                        itemFound = true;
                    }
                }
                if (!itemFound)
                {
                    result_register = 0;
                    return;
                }
            }
            for (int s = 0; s < CountItems_arg1; s++)
            {
                GiveItemIndexToNPC(talker, at(ItemIndicesToGive_Array + s));
            }
            result_register = 1;
        }
    }//end class
}//end namespace