using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;

namespace OpenHOI3.Sim.Multiplayer;

/// <summary>A host's open port: each machine that connects becomes a <see cref="CLineLink"/> (<c>docs/multiplayer.md</c>, section 4.1).</summary>
public sealed class CLineListener : IDisposable
{
	/// <summary>How often a loopback listener tries again for a port free in both families, when the system picks it.</summary>
	private const int LoopbackTries = 10;

	private readonly List<TcpListener> _listeners = new();

	/// <param name="port">The port to listen on; nought for one the system picks, which <see cref="Port"/> then names.</param>
	/// <param name="loopbackOnly">
	/// Whether only this machine may connect, by 127.0.0.1 or ::1. The tests listen so: Windows asks nothing of a program
	/// listening on its loopback alone, where it asks whether to let a new one listen on the network.
	/// </param>
	public CLineListener(int port = CLineLink.DefaultPort, bool loopbackOnly = false)
	{
		if (loopbackOnly)
		{
			ListenOnLoopback(port);
			return;
		}
		// One socket for both families where the machine has IPv6: a machine may join by an IPv4 or an IPv6 address.
		TcpListener listener;
		if (Socket.OSSupportsIPv6)
		{
			listener = new TcpListener(IPAddress.IPv6Any, port);
			listener.Server.DualMode = true;
		}
		else
		{
			listener = new TcpListener(IPAddress.Any, port);
		}
		listener.Start();
		_listeners.Add(listener);
	}

	/// <summary>
	/// Two sockets, 127.0.0.1 and ::1 on one port: a dual-mode socket on ::1 takes no IPv4 connection. Where the system
	/// picks the port, one free for IPv4 may be taken for IPv6, and another is tried.
	/// </summary>
	private void ListenOnLoopback(int port)
	{
		for (int attempt = 0; ; attempt++)
		{
			var four = new TcpListener(IPAddress.Loopback, port);
			four.Start();
			if (!Socket.OSSupportsIPv6)
			{
				_listeners.Add(four);
				return;
			}
			var six = new TcpListener(IPAddress.IPv6Loopback, ((IPEndPoint)four.LocalEndpoint).Port);
			try
			{
				six.Start();
			}
			catch (SocketException) when (port == 0 && attempt + 1 < LoopbackTries)
			{
				four.Stop();
				continue;
			}
			catch
			{
				four.Stop();
				throw;
			}
			_listeners.Add(four);
			_listeners.Add(six);
			return;
		}
	}

	/// <summary>The port listened on.</summary>
	public int Port => ((IPEndPoint)_listeners[0].LocalEndpoint).Port;

	/// <summary>The next machine that has connected, where one has.</summary>
	public bool TryAccept(out CLineLink link)
	{
		foreach (TcpListener listener in _listeners)
		{
			if (listener.Pending())
			{
				link = new CLineLink(listener.AcceptTcpClient());
				return true;
			}
		}
		link = null!;
		return false;
	}

	public void Dispose()
	{
		foreach (TcpListener listener in _listeners)
		{
			listener.Stop();
		}
	}
}
