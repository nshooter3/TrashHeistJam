using Devhouse.Tools.Coroutines.TaskRoutines;
using Devhouse.Tools.UI.Modals;
using UnityEngine;

namespace Devhouse.Tools.Utilities
{
    public class TimedModal : BasicModal
    {
        public float timeUntilClose = 5f;
        public bool closeInstantlyAfterTime = true;

        private TaskRoutine closeAfterDelayTask;

        public override void OpenModal(bool instantly)
        {
            if (IsOpen) return;

            base.OpenModal(instantly);

            closeAfterDelayTask?.Cancel();
            closeAfterDelayTask = TaskRoutine.Delay(timeUntilClose, () => CloseModal(closeInstantlyAfterTime));
        }

        public override void CloseModal(bool instantly)
        {
            if (!IsOpen) return;
            base.CloseModal(instantly);

            closeAfterDelayTask?.Cancel();
        }
    }
}
