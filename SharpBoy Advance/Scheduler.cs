using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SharpBoy_Advance
{
    public class Scheduler
    {
        public ulong GlobalClock { get; private set; } = 0;   

        private PriorityQueue<Action,ulong> eventQueue = new PriorityQueue<Action, ulong>();

        public void AddCycles(int cycles)
        {
            GlobalClock += (ulong)cycles;
            ulong Priority = 0;
            Action action = null;
            eventQueue.TryPeek(out action, out Priority);
            while (eventQueue.Count > 0 && Priority <= GlobalClock)
            {
                Action hardwareEvent = eventQueue.Dequeue();
                hardwareEvent.Invoke();
            }
        }
        public void ScheduleEvent(ulong targetCycle, Action hardwareEvent)
        {
            eventQueue.Enqueue(hardwareEvent, targetCycle);
        }

    }
}
