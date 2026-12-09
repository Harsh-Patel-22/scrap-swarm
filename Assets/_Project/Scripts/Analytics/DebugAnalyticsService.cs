using System.Text;
using UnityEngine;

namespace ScrapSwarm.Analytics
{
    /// <summary>
    /// Writes each event to the Console, for example: [Analytics] level_up {level: 3, pickedUpgradeId: thrusters}.
    /// No backend: it shows where the game is instrumented, and the events can be checked while playing.
    /// </summary>
    public sealed class DebugAnalyticsService : IAnalyticsService
    {
        private readonly StringBuilder builder = new StringBuilder(128);

        public void LogEvent(string name, params AnalyticsParam[] parameters)
        {
            builder.Clear();
            builder.Append("[Analytics] ").Append(name);

            if (parameters != null && parameters.Length > 0)
            {
                builder.Append(" {");
                for (int i = 0; i < parameters.Length; i++)
                {
                    if (i > 0)
                    {
                        builder.Append(", ");
                    }

                    builder.Append(parameters[i].Name).Append(": ").Append(parameters[i].Value);
                }

                builder.Append('}');
            }

            Debug.Log(builder.ToString());
        }
    }
}
