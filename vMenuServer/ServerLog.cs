using CitizenFX.Core;

namespace vMenuServer
{
    /// <summary>
    /// Hands log lines to server/logging.lua, which posts them to the Discord webhooks.
    /// Send the line before dropping a player: their name and identifiers are read right away.
    /// </summary>
    internal static class ServerLog
    {
        internal static void Staff(string action, Player actor, Player target = null, string details = null) => Send("staff", action, actor, target, details);

        internal static void Security(string action, Player actor, string details = null) => Send("security", action, actor, null, details);

        internal static void Message(Player actor, Player target, string message) => Send("messages", "Private message", actor, target, message);

        private static void Send(string category, string action, Player actor, Player target, string details)
        {
            BaseScript.TriggerEvent("vMenu:Internal:Log", category, action, actor?.Handle ?? "", target?.Handle ?? "", details ?? "", actor == null ? "Server console" : "");
        }
    }
}
