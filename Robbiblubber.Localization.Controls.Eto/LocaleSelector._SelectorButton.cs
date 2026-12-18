namespace Robbiblubber.Localization.Controls;

using Eto.Drawing;
using Eto.Forms;

using Robbiblubber.Spellbook.Controls;
using Robbiblubber.Spellbook.Controls.Themes;

using Slot = Robbiblubber.Localization.Controls.LocaleSelectorColors._Slot;



public partial class LocaleSelector
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [class] _SelectorButton                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>This class implements the button of the button styles.</summary>
	/// <remarks>The button is a themed button, so it takes part in the keyboard navigation and the accessibility of the Spellbook
	///          controls; it draws its own face with the colors of the selector.</remarks>
	private sealed class _SelectorButton: ThemedButton
	{
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// private constants                                                                                            //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <summary>Width of the arrow box of the drop-down button style in logical pixels.</summary>
		private const int _ARROW_BOX_WIDTH = 16;

		/// <summary>Width of the arrow area of the arrow button style in logical pixels.</summary>
		private const int _ARROW_WIDTH = 12;

		/// <summary>Half width of the arrow in logical pixels.</summary>
		private const float _ARROW_SIZE = 4f;



		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// private members                                                                                              //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <summary>Selector.</summary>
		private readonly LocaleSelector _Owner;

		/// <summary>Icon of the selected locale.</summary>
		private Icon? _IconValue = null;

		/// <summary>Determines if the mouse is over the button.</summary>
		private bool _Hot = false;

		/// <summary>Determines if the menu is open.</summary>
		private bool _PressedValue = false;



		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// constructors                                                                                                 //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <summary>Creates a new instance of this class.</summary>
		/// <param name="owner">Selector.</param>
		/// <param name="style">Style.</param>
		public _SelectorButton(LocaleSelector owner, LocaleSelectorStyle style): base()
		{
			_Owner = owner;
			_Style = style;
		}



		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// private static methods                                                                                       //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <summary>Gets the width of the arrow area of a style.</summary>
		/// <param name="style">Style.</param>
		/// <returns>Returns the width in logical pixels.</returns>
		private static int _GetArrowWidth(LocaleSelectorStyle style)
		{
			return style switch
			{
				LocaleSelectorStyle.DROPDOWN_BUTTON => _ARROW_BOX_WIDTH,
				LocaleSelectorStyle.ARROW_BUTTON => _ARROW_WIDTH,
				_ => 0
			};
		}



		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// private methods                                                                                              //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <summary>Gets an effective color of the selector.</summary>
		/// <param name="slot">Color slot.</param>
		/// <returns>Returns the color.</returns>
		private Color _Color(Slot slot)
		{
			return _Owner._Colors._Get(slot);
		}


		/// <summary>Gets the background of the selector.</summary>
		/// <returns>Returns the first background color of the selector or its parents that is not transparent, otherwise the
		///          back color of the theme.</returns>
		private Color _GetOwnerBack()
		{
			for(Control? i = _Owner; i is not null; i = i.Parent)
			{
				if(i.BackgroundColor.A > 0f) { return i.BackgroundColor; }
			}
			return _Owner._Colors.EffectiveTheme[ThemeColor.BACK];
		}


		/// <summary>Gets the bounds of the arrow area.</summary>
		/// <param name="rightToLeft">Determines if the button is laid out from right to left.</param>
		/// <returns>Returns the bounds, an empty rectangle if the style has no arrow.</returns>
		private RectangleF _GetArrowBounds(bool rightToLeft)
		{
			int width = _GetArrowWidth(_Style);
			if(width == 0) { return RectangleF.Empty; }

			float w = Math.Min(width, Math.Max(0f, Width - 2f));
			return new RectangleF((rightToLeft ? 1f : (Width - 1f - w)), 1f, w, Math.Max(0f, Height - 2f));
		}



		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// internal properties                                                                                          //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <summary>Style.</summary>
		internal LocaleSelectorStyle _Style
		{
			get;
		}


		/// <summary>Gets or sets the icon of the selected locale.</summary>
		internal Icon? _Icon
		{
			get { return _IconValue; }
			set
			{
				_IconValue = value;
				Invalidate();
			}
		}


		/// <summary>Gets or sets if the menu is open.</summary>
		internal bool _Pressed
		{
			get { return _PressedValue; }
			set
			{
				if(value == _PressedValue) { return; }

				_PressedValue = value;
				Invalidate();
			}
		}



		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// internal methods                                                                                             //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <summary>Gets the fixed size of the button.</summary>
		/// <returns>Returns the size in logical pixels.</returns>
		internal Size _GetSize()
		{
			return new Size(_BUTTON_SIZE + _GetArrowWidth(_Style), _BUTTON_SIZE);
		}



		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// [override] ThemedButton                                                                                      //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <inheritdoc/>
		protected override Size _Measure()
		{
			return _GetSize();
		}


		/// <inheritdoc/>
		/// <remarks>Down and F4 open the menu, like Space and Enter.</remarks>
		protected override void OnKeyDown(KeyEventArgs e)
		{
			base.OnKeyDown(e);
			if(e.Handled || !Enabled || ((e.KeyData != Keys.Down) && (e.KeyData != Keys.F4))) { return; }

			e.Handled = true;
			PerformClick();
		}


		/// <inheritdoc/>
		protected override void OnMouseEnter(MouseEventArgs e)
		{
			base.OnMouseEnter(e);
			_Hot = true;
			Invalidate();
		}


		/// <inheritdoc/>
		protected override void OnMouseLeave(MouseEventArgs e)
		{
			base.OnMouseLeave(e);
			_Hot = false;
			Invalidate();
		}


		/// <inheritdoc/>
		/// <remarks>The themed button paints and updates its accessible state first; the selector button paints its face over it.</remarks>
		protected override void OnPaint(PaintEventArgs e)
		{
			base.OnPaint(e);

			Graphics g = e.Graphics;
			bool enabled = Enabled;
			bool focused = (enabled && HasFocus);
			bool rightToLeft = TextDirection.IsRightToLeft(this);
			bool boxed = (_Style == LocaleSelectorStyle.DROPDOWN_BUTTON);
			RectangleF arrow = _GetArrowBounds(rightToLeft);
			RectangleF bounds = new(0f, 0f, Width, Height);

			Color back;
			Color? border = null;
			if(boxed)
			{
				back = (!enabled ? _Color(Slot.DISABLED_BACK_COLOR) : (_Pressed ? _Color(Slot.PRESSED_BACK_COLOR) : (_Hot ? _Color(Slot.HOT_BACK_COLOR) : _Color(Slot.BACK_COLOR))));
				border = (!enabled ? _Color(Slot.DISABLED_BORDER_COLOR) : (focused ? _Color(Slot.FOCUS_COLOR) : ((_Hot || _Pressed) ? _Color(Slot.HOT_BORDER_COLOR) : _Color(Slot.BORDER_COLOR))));
			}
			else
			{
				back = ((!enabled || (!_Hot && !_Pressed)) ? _GetOwnerBack() : (_Pressed ? _Color(Slot.PRESSED_BACK_COLOR) : _Color(Slot.HOT_BACK_COLOR)));
				if(enabled && (_Hot || _Pressed)) { border = _Color(Slot.HOT_BORDER_COLOR); }
			}

			g.FillRectangle(back, bounds);

			if(!arrow.IsEmpty)
			{
				if(boxed) { g.FillRectangle(((enabled && (_Hot || _Pressed)) ? _Color(Slot.BUTTON_HOT_BACK_COLOR) : _Color(Slot.BUTTON_BACK_COLOR)), arrow); }

				float cx = arrow.X + (arrow.Width / 2f), cy = arrow.Y + (arrow.Height / 2f);
				g.AntiAlias = true;
				using(Pen pen = new(enabled ? _Color(Slot.BUTTON_FORE_COLOR) : _Color(Slot.DISABLED_FORE_COLOR), 1.35f) { LineJoin = PenLineJoin.Round, LineCap = PenLineCap.Round })
				{
					g.DrawLines(pen, new PointF(cx - _ARROW_SIZE, cy - (_ARROW_SIZE / 2f)), new PointF(cx, cy + (_ARROW_SIZE / 2f)), new PointF(cx + _ARROW_SIZE, cy - (_ARROW_SIZE / 2f)));
				}
				g.AntiAlias = false;
			}

			if(_Icon is not null)
			{
				float left = ((arrow.IsEmpty || !rightToLeft) ? 0f : arrow.Right);
				float right = ((arrow.IsEmpty || rightToLeft) ? Width : arrow.Left);
				float size = Math.Min(_BUTTON_IMAGE_SIZE, Math.Min(right - left, Height));
				RectangleF image = new(left + (((right - left) - size) / 2f), (Height - size) / 2f, size, size);

				g.ImageInterpolation = ImageInterpolation.High;
				g.DrawImage(_Icon, image);
				if(!enabled) { g.FillRectangle(new Color(back, 0.6f), image); }
			}

			if(border is not null)
			{
				using Pen pen = new(border.Value, 1f);
				g.DrawRectangle(pen, 0.5f, 0.5f, Width - 1f, Height - 1f);
			}

			if(focused && !boxed)
			{
				using Pen pen = new(_Color(Slot.FOCUS_COLOR), 1f) { DashStyle = DashStyles.Dot };
				g.DrawRectangle(pen, 2.5f, 2.5f, Width - 5f, Height - 5f);
			}
		}
	}
}
