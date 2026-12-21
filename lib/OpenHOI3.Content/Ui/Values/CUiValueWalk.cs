using System.Collections.Generic;

namespace OpenHOI3.Content.Ui.Values;

/// <summary>Every value under a block of keys - a list's items, a block's keys, depth first - and every token an expression names.</summary>
public static class CUiValueWalk
{
	/// <summary>Every value of these keys and under them; a block of nodes' nodes are not entered.</summary>
	public static IEnumerable<CUiValue> Values(CUiProps props)
	{
		foreach (CUiProp prop in props.All)
		{
			foreach (CUiValue value in Values(prop.Value))
			{
				yield return value;
			}
		}
	}

	public static IEnumerable<CUiValue> Values(CUiValue value)
	{
		yield return value;
		foreach (CUiValue item in value.Items)
		{
			foreach (CUiValue under in Values(item))
			{
				yield return under;
			}
		}
		if (value.Block is { } block)
		{
			foreach (CUiValue under in Values(block))
			{
				yield return under;
			}
		}
	}

	/// <summary>The tokens a value names: itself, or the terms of its expression.</summary>
	public static IEnumerable<CUiTokenRef> Tokens(CUiValue value)
	{
		if (value.Token is { } token)
		{
			yield return token;
		}
		if (value.Expression is { } expr)
		{
			foreach (CUiTokenRef term in Tokens(expr))
			{
				yield return term;
			}
		}
	}

	private static IEnumerable<CUiTokenRef> Tokens(CUiExpr expr)
	{
		if (expr.Token is { } token)
		{
			yield return token;
		}
		foreach (CUiExpr operand in expr.Operands)
		{
			foreach (CUiTokenRef term in Tokens(operand))
			{
				yield return term;
			}
		}
	}
}
