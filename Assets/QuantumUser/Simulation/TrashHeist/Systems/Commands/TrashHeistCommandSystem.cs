using System.Runtime.CompilerServices;
using Photon.Deterministic;
using Quantum.Core;
using Quantum.Devhouse;
using UnityEngine;
using UnityEngine.Scripting;

namespace Quantum.TrashHeist
{
    [Preserve]
    public class TrashHeistCommandSystem : SystemMainThread
    {
        public override void Update(Frame frame)
        {
            for (int i = 0; i < frame.MaxPlayerCount; i++)
                RunCommandsForPlayer(frame, frame.GetPlayerCommand(i));
        }

        //Justification: we call this function multiple times per frame and it utilizies recursion to resolve compound commands, so inlining it should improve performance nicely
        //it's also only called in Update (and itself) so the code bloat is limited.
        [MethodImpl(MethodImplOptions.AggressiveInlining)] 
        //TO ADD A New Command, you must do 3(ish) things:
        //1. write it as a class in the Quantum namespace inheriting from DeterministicCommand
        //  a. define any parameters you want to pass in as public member fields
        //  b. serialize all those parameters in the inherited Serialize() function
        //  c. give it an Execute() method that takes in parameters of those types
        //2. add it to the command pool in CommandSetup.User.cs
        //3. execute it here inside RunCommandsForPlayer(), passing the necessary deserialized
        //  data it received into the Execute() function

        /// <summary>
        /// Only one command is received per player in Quantum. Not sure if compound commands are 
        /// automatically created or if they must be done manually (or if it just queues them up?).
        /// <para/>
        /// This function is recursively called for the commands contained in CompoundCommands to deal with nesting.
        /// </summary>
        /// <param name="f">Current Frame object</param>
        /// <param name="playerCommand">The command received</param>
        protected void RunCommandsForPlayer(Frame f, DeterministicCommand playerCommand)
        {
            //Each player can only send one command per frame.
            //(compound commands are sent as a single bundled command and are thus handled recursively)
            switch (playerCommand)
            {
                //compound commands can be nested.
                case CompoundCommand compoundCommand:
                    foreach (DeterministicCommand nestedCommand in compoundCommand.Commands)
                        RunCommandsForPlayer(f, nestedCommand);
                    break;

                //covers all descendant commands
                case AbstractDevhouseDeterministicCommand command:
                    command.Execute(f);
                    break;

                ///////////// specific cases /////////////

                case null:
                    break;

                default:
                    BetterLog.Error(f, $"Received command with runtime type {playerCommand.CommandType} that didn't fit into the switch case. " +
                        $"Command {playerCommand.CommandType} was likely not executed/processed.");
                    break;
            }
        }
    }
}
