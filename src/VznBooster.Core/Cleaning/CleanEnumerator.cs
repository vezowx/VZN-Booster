using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading;

namespace VznBooster.Core.Cleaning;

public static class CleanEnumerator
{
	[CompilerGenerated]
	private sealed class _003CEnumerateFiles_003Ed__0 : IEnumerable<FileInfo>, IEnumerable, IEnumerator<FileInfo>, IEnumerator, IDisposable
	{
		private int _003C_003E1__state;

		private FileInfo _003C_003E2__current;

		private int _003C_003El__initialThreadId;

		private CleanCategory category;

		public CleanCategory _003C_003E3__category;

		private CleanPathValidator validator;

		public CleanPathValidator _003C_003E3__validator;

		private CancellationToken ct;

		public CancellationToken _003C_003E3__ct;

		private EnumerationOptions _003Coptions_003E5__2;

		private IEnumerator<string> _003C_003E7__wrap2;

		private IEnumerator<string> _003C_003E7__wrap3;

		FileInfo IEnumerator<FileInfo>.Current
		{
			[DebuggerHidden]
			get
			{
				return _003C_003E2__current;
			}
		}

		object IEnumerator.Current
		{
			[DebuggerHidden]
			get
			{
				return _003C_003E2__current;
			}
		}

		[DebuggerHidden]
		public _003CEnumerateFiles_003Ed__0(int _003C_003E1__state)
		{
			this._003C_003E1__state = _003C_003E1__state;
			_003C_003El__initialThreadId = Environment.CurrentManagedThreadId;
		}

		[DebuggerHidden]
		void IDisposable.Dispose()
		{
			int num = _003C_003E1__state;
			if ((uint)(num - -4) <= 1u || num == 1)
			{
				try
				{
					if (num == -4 || num == 1)
					{
						try
						{
						}
						finally
						{
							_003C_003Em__Finally2();
						}
					}
				}
				finally
				{
					_003C_003Em__Finally1();
				}
			}
			_003Coptions_003E5__2 = null;
			_003C_003E7__wrap2 = null;
			_003C_003E7__wrap3 = null;
			_003C_003E1__state = -2;
		}

		private bool MoveNext()
		{
			try
			{
				int num = _003C_003E1__state;
				if (num != 0)
				{
					if (num != 1)
					{
						return false;
					}
					_003C_003E1__state = -4;
					goto IL_0131;
				}
				_003C_003E1__state = -1;
				ArgumentNullException.ThrowIfNull(category, "category");
				ArgumentNullException.ThrowIfNull(validator, "validator");
				_003Coptions_003E5__2 = new EnumerationOptions
				{
					RecurseSubdirectories = category.Recursive,
					IgnoreInaccessible = true,
					AttributesToSkip = (FileAttributes.System | FileAttributes.ReparsePoint),
					ReturnSpecialDirectories = false
				};
				_003C_003E7__wrap2 = category.Roots.GetEnumerator();
				_003C_003E1__state = -3;
				goto IL_014b;
				IL_0131:
				while (_003C_003E7__wrap3.MoveNext())
				{
					string current = _003C_003E7__wrap3.Current;
					ct.ThrowIfCancellationRequested();
					if (validator.IsAllowed(current, out string _))
					{
						_003C_003E2__current = new FileInfo(current);
						_003C_003E1__state = 1;
						return true;
					}
				}
				_003C_003Em__Finally2();
				_003C_003E7__wrap3 = null;
				goto IL_014b;
				IL_014b:
				string current2;
				do
				{
					if (_003C_003E7__wrap2.MoveNext())
					{
						current2 = _003C_003E7__wrap2.Current;
						continue;
					}
					_003C_003Em__Finally1();
					_003C_003E7__wrap2 = null;
					return false;
				}
				while (!Directory.Exists(current2) || (File.GetAttributes(current2) & FileAttributes.ReparsePoint) != 0);
				_003C_003E7__wrap3 = Directory.EnumerateFiles(current2, category.FilePattern, _003Coptions_003E5__2).GetEnumerator();
				_003C_003E1__state = -4;
				goto IL_0131;
			}
			catch
			{
				//try-fault
				((IDisposable)this).Dispose();
				throw;
			}
		}

		bool IEnumerator.MoveNext()
		{
			//ILSpy generated this explicit interface implementation from .override directive in MoveNext
			return this.MoveNext();
		}

		private void _003C_003Em__Finally1()
		{
			_003C_003E1__state = -1;
			if (_003C_003E7__wrap2 != null)
			{
				_003C_003E7__wrap2.Dispose();
			}
		}

		private void _003C_003Em__Finally2()
		{
			_003C_003E1__state = -3;
			if (_003C_003E7__wrap3 != null)
			{
				_003C_003E7__wrap3.Dispose();
			}
		}

		[DebuggerHidden]
		void IEnumerator.Reset()
		{
			throw new NotSupportedException();
		}

		[DebuggerHidden]
		IEnumerator<FileInfo> IEnumerable<FileInfo>.GetEnumerator()
		{
			_003CEnumerateFiles_003Ed__0 _003CEnumerateFiles_003Ed__;
			if (_003C_003E1__state == -2 && _003C_003El__initialThreadId == Environment.CurrentManagedThreadId)
			{
				_003C_003E1__state = 0;
				_003CEnumerateFiles_003Ed__ = this;
			}
			else
			{
				_003CEnumerateFiles_003Ed__ = new _003CEnumerateFiles_003Ed__0(0);
			}
			_003CEnumerateFiles_003Ed__.category = _003C_003E3__category;
			_003CEnumerateFiles_003Ed__.validator = _003C_003E3__validator;
			_003CEnumerateFiles_003Ed__.ct = _003C_003E3__ct;
			return _003CEnumerateFiles_003Ed__;
		}

		[DebuggerHidden]
		IEnumerator IEnumerable.GetEnumerator()
		{
			return ((IEnumerable<FileInfo>)this).GetEnumerator();
		}
	}

	[IteratorStateMachine(typeof(_003CEnumerateFiles_003Ed__0))]
	public static IEnumerable<FileInfo> EnumerateFiles(CleanCategory category, CleanPathValidator validator, CancellationToken ct)
	{
		//yield-return decompiler failed: Unexpected instruction in Iterator.Dispose()
		return new _003CEnumerateFiles_003Ed__0(-2)
		{
			_003C_003E3__category = category,
			_003C_003E3__validator = validator,
			_003C_003E3__ct = ct
		};
	}
}
