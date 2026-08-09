using HutongGames.PlayMaker;

namespace BetterReaper;

internal sealed class ListenForBindComplete(FsmEvent fsmEvent) : FsmStateAction {
	private static readonly HashSet<ListenForBindComplete> instances = [];

	internal FsmEvent fsmEvent = fsmEvent;

	public override void OnEnter() {
		BlocksFinish = false;
		instances.Add(this);
	}

	public override void OnExit() =>
		instances.Remove(this);

	private void OnNotify() {
		Fsm.Event(fsmEvent);
		Finish();
	}

	internal static void NotifyAll() {
		Plugin.Logger.LogDebug("Notifying bind complete");
		foreach (ListenForBindComplete listener in instances.ToArray()) {
			listener.OnNotify();
		}
	}
}
