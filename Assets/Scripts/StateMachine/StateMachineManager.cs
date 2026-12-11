// Author : Romain Chevalier

namespace Com.IsartDigital.StateMachine
{
    public class StateMachineManager
    {
        public IState CurrentState { get; private set; }

        public void UpdateState() => CurrentState?.UpdateState();

        public void ChangeState(IState pNewState)
        {
            if (CurrentState == pNewState) return;

            CurrentState?.ExitState();
            CurrentState = pNewState;
            CurrentState?.EnterState();
        }
    }
}