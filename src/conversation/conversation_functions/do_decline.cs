namespace Underworld
{
    public partial class ConversationVM : UWClass
    {
        public static void do_decline(uwObject talker)
        {
            ReturnTradeObjectsToNPC(talker, OnlyUnselected: false);
        }
    }//end class
}//end namespace