/// <summary>
/// COURSE CONCEPT: State pattern (CRC: SurvivorState).
/// Each behaviour is its own class with Enter / Update / Exit. A Survivor runs exactly one state at a time
/// and swaps with ChangeState(). Adding a new behaviour means adding a class, not editing a big switch.
/// </summary>
public abstract class SurvivorState
{
    protected readonly Survivor survivor;

    protected SurvivorState(Survivor owner) { survivor = owner; }

    public virtual void Enter() { }
    public abstract void Update();
    public virtual void Exit() { }
}
