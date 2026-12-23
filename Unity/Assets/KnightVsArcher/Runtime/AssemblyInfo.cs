using System.Runtime.CompilerServices;

// Lets the editor tools (smoke-test harness) call the runtime's internal test hooks.
[assembly: InternalsVisibleTo("Assembly-CSharp-Editor")]
