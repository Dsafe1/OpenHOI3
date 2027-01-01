using System.Collections.Generic;
using System.Diagnostics;
using Godot;
using OpenHOI3.Loading;

namespace OpenHOI3.Ui;

/// <summary>
/// Ours: the declared windows drawn once while the front end's files are read, where the end of every game's loading drew all of them
/// (<c>docs/mechanics/loadingscreen.md</c>, section 4). The files are read on threads of their own, and the main thread has nothing to do
/// but the loading screen's picture: windows are made there in one frame, put up and drawn in the next where nobody sees them
/// (<see cref="CUiUnseenView"/>), and let go. As every piece of the loading's that holds a frame does, it waits for a picture that holds
/// still (<see cref="CLoadingScreen.Fading"/>), and nothing waits for it: it is let go before the menu comes up, whose own pictures it
/// never touches.
/// <para>The client keeps what has been drawn, and under which look (<see cref="CUiClient.StillUnseen"/>): what is not done when a game
/// is entered is done by that game's loading screen, as ever, and nothing twice.</para>
/// </summary>
public partial class CUiUnseenAhead : Node
{
	/// <summary>How long a frame is given to the making of windows, in seconds: another is begun only while less has gone.</summary>
	private const double EachFrame = 0.010;

	/// <summary>How often each window is drawn, as the loading screen draws it: what is asked of the renderer in one frame may be there in the next.</summary>
	private const int Times = 2;

	private readonly CUiClient _client;
	private readonly CLoadingScreen _screen;
	private readonly CUiUnseenView _view = new();

	private CUiUnseenUnder? _under;
	private Queue<CUiUnseen> _left = new();
	private List<(CUiUnseen What, Node Made)> _made = new(), _up = new();
	private int _times;
	private int _drawn;
	private double _worked;

	public CUiUnseenAhead(CUiClient client, CLoadingScreen screen)
	{
		(_client, _screen) = (client, screen);
		Name = "UnseenAhead";
		AddChild(_view);
	}

	/// <summary>What was made goes too: a node never put in the tree is freed by nobody else.</summary>
	public override void _ExitTree()
	{
		LetGo(_made);
		LetGo(_up);
		if (_drawn > 0)
		{
			GD.Print($"Declared windows drawn ahead: {_drawn} in {_worked:0} ms of the loading's frames.");
		}
	}

	public override void _Process(double delta)
	{
		if (!DisplayServer.WindowCanDraw() || !IsInstanceValid(_screen) || _screen.Fading)
		{
			return;
		}
		long began = Stopwatch.GetTimestamp();
		Window root = GetTree().Root;
		if (_under != _client.UnseenUnder(root))
		{
			Begin(root);                                        // or begin again: the window was given another size meanwhile
		}
		else
		{
			Step(_under, began);
		}
		_worked += Stopwatch.GetElapsedTime(began).TotalMilliseconds;
	}

	private void Begin(Window root)
	{
		LetGo(_made);
		LetGo(_up);
		// The canvas told, which else the first window of the screen's tells: before there is one the look is that of a canvas 1920 wide.
		_client.CanvasResized(root.GetVisibleRect().Size.X, root.GetFinalTransform().Scale.X);
		_under = _client.UnseenUnder(root);
		_view.Cover(root);
		_left = new Queue<CUiUnseen>(_client.StillUnseen(_under));
	}

	/// <summary>One frame's work: the windows drawn often enough go and the ones made are put up; or, while some are up, the next are made.</summary>
	private void Step(CUiUnseenUnder under, long began)
	{
		if (_up.Count > 0 && _times >= Times)
		{
			foreach ((CUiUnseen what, Node _) in _up)
			{
				_client.NoteDrawn(what, under);
				_drawn++;
			}
			LetGo(_up);
		}
		if (_up.Count == 0 && _made.Count > 0)
		{
			(_made, _up) = (_up, _made);
			foreach ((CUiUnseen what, Node made) in _up)
			{
				CUiClient.PutUnseen(what, made, _view);
			}
			_times = 1;
			_view.DrawNow();
			return;
		}
		while (_left.Count > 0 && Stopwatch.GetElapsedTime(began).TotalSeconds < EachFrame)
		{
			CUiUnseen what = _left.Dequeue();
			if (_client.MakeUnseen(what) is { } made)
			{
				_made.Add((what, made));
			}
			else
			{
				_client.NoteDrawn(what, under);                 // there is nothing to draw of it
			}
		}
		if (_up.Count > 0)
		{
			_times++;
			_view.DrawNow();
		}
		else if (_left.Count == 0 && _made.Count == 0)
		{
			QueueFree();
		}
	}

	private static void LetGo(List<(CUiUnseen What, Node Made)> windows)
	{
		foreach ((CUiUnseen _, Node made) in windows)
		{
			if (IsInstanceValid(made))
			{
				made.QueueFree();
			}
		}
		windows.Clear();
	}
}
