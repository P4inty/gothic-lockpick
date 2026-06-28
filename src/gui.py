"""Floating overlay GUI for Gothic Remake lockpicking."""

import customtkinter as ctk
import threading
import time
from src.pipeline import solve_from_pins

ctk.set_appearance_mode("dark")
ctk.set_default_color_theme("dark-blue")

ACCENT = "#0e8a6a"
ACCENT_HOVER = "#0b6b53"
BG = "#1a1d22"
BG_HOVER = "#252830"
MUTED = "#3a3f47"
INK = "#9aa3ab"
DOT_SIZE = 28


class ProgressPopup(ctk.CTkToplevel):
    """Always-on-top popup showing execution progress, centered on screen."""

    def __init__(self, total: int):
        super().__init__()
        self.title("Executing...")
        self.attributes("-topmost", True)
        self.geometry("320x140")
        self.resizable(False, False)
        self.protocol("WM_DELETE_WINDOW", lambda: None)
        self.overrideredirect(True)

        self.total = total
        self.aborted = False

        # Center on screen
        self.update_idletasks()
        sw = self.winfo_screenwidth()
        sh = self.winfo_screenheight()
        px = (sw - 320) // 2
        py = (sh - 140) // 2
        self.geometry(f"+{px}+{py}")

        frame = ctk.CTkFrame(self, fg_color="#0f1115", corner_radius=12)
        frame.pack(fill="both", expand=True, padx=2, pady=2)

        self.label = ctk.CTkLabel(
            frame, text=f"Step 1 / {total}",
            font=ctk.CTkFont(size=28, weight="bold"),
            text_color=ACCENT,
        )
        self.label.pack(pady=(20, 6))

        # Progress bar
        self.bar = ctk.CTkProgressBar(frame, width=260, height=8,
                                       progress_color=ACCENT, fg_color=MUTED)
        self.bar.pack(pady=(0, 6))
        self.bar.set(0)

        self.hint = ctk.CTkLabel(
            frame, text="ESC to abort",
            font=ctk.CTkFont(size=12),
            text_color=INK,
        )
        self.hint.pack()

    def update_step(self, step: int):
        self.label.configure(text=f"Step {step} / {self.total}")
        self.bar.set(step / self.total)

    def mark_aborted(self):
        self.aborted = True
        self.label.configure(text="Aborted", text_color="#e74c3c")
        self.hint.configure(text="")


class LockpickOverlay:
    def __init__(self):
        self.root = ctk.CTk()
        self.root.title("Lockpick")
        self.root.attributes("-topmost", True)
        self.root.geometry("400x520")
        self.root.minsize(340, 400)
        self.root.attributes("-alpha", 0.99)

        self.n_plates = 5
        self.pins = [4] * self.n_plates
        self._dot_buttons: list[list[ctk.CTkButton]] = []
        self.last_solution: list[tuple[int, str]] | None = None

        # ESC hotkey
        self._abort_flag = threading.Event()
        try:
            import keyboard as kb
            kb.add_hotkey("esc", self._on_esc)
            self._kb = kb
        except Exception:
            self._kb = None

        self._build_ui()

    # ------------------------------------------------------------------
    def _on_esc(self):
        self._abort_flag.set()

    # ------------------------------------------------------------------
    def _build_ui(self):
        header = ctk.CTkFrame(self.root, fg_color="transparent")
        header.pack(fill="x", padx=12, pady=(10, 0))
        ctk.CTkLabel(
            header, text="🔓 Lockpick",
            font=ctk.CTkFont(size=18, weight="bold"),
        ).pack(side="left")
        ctk.CTkLabel(
            header, text="Gothic Remake",
            font=ctk.CTkFont(size=12), text_color=INK,
        ).pack(side="right")

        ctk.CTkLabel(self.root, text="Plates").pack(pady=(10, 4))
        plate_frame = ctk.CTkFrame(self.root, fg_color="transparent")
        plate_frame.pack()
        for n in range(3, 9):
            ctk.CTkButton(
                plate_frame, text=str(n), width=38, height=28,
                command=lambda v=n: self._set_plates(v),
                fg_color=BG, hover_color=BG_HOVER,
            ).pack(side="left", padx=2)

        ctk.CTkLabel(self.root, text="Pin positions").pack(pady=(14, 4))
        self.pin_frame = ctk.CTkFrame(self.root, fg_color="transparent")
        self.pin_frame.pack()
        self._build_pin_grid()

        btn_row = ctk.CTkFrame(self.root, fg_color="transparent")
        btn_row.pack(pady=(14, 6))
        ctk.CTkButton(
            btn_row, text="🔍 Solve", command=self._solve,
            fg_color=ACCENT, hover_color=ACCENT_HOVER,
            height=36, width=120,
        ).pack(side="left", padx=4)
        ctk.CTkButton(
            btn_row, text="▶ Execute", command=self._execute,
            fg_color="#2563c9", hover_color="#1d4ed8",
            height=36, width=120,
        ).pack(side="left", padx=4)

        ctk.CTkLabel(self.root, text="Solution").pack(pady=(10, 2))
        self.output = ctk.CTkTextbox(
            self.root, height=180,
            font=ctk.CTkFont(family="Consolas", size=13),
            fg_color="#0f1115", border_color="#1e2126",
            border_width=1, corner_radius=8,
        )
        self.output.pack(fill="both", expand=True, padx=12, pady=(0, 10))

    # ------------------------------------------------------------------
    def _build_pin_grid(self):
        for child in self.pin_frame.winfo_children():
            child.destroy()
        self._dot_buttons = []
        self.pins = [4] * self.n_plates

        header_row = ctk.CTkFrame(self.pin_frame, fg_color="transparent")
        header_row.pack()
        ctk.CTkLabel(header_row, text="", width=24).pack(side="left", padx=4)
        for pos in range(1, 8):
            ctk.CTkLabel(
                header_row, text=str(pos), width=DOT_SIZE,
                font=ctk.CTkFont(size=11), text_color=INK,
            ).pack(side="left", padx=1)

        for plate_idx in range(self.n_plates):
            row = ctk.CTkFrame(self.pin_frame, fg_color="transparent")
            row.pack(pady=2)
            ctk.CTkLabel(
                row, text=str(plate_idx + 1), width=24,
                font=ctk.CTkFont(size=11, weight="bold"),
                text_color=INK,
            ).pack(side="left", padx=4)
            dot_row: list[ctk.CTkButton] = []
            for pos in range(1, 8):
                dot = ctk.CTkButton(
                    row, text="", width=DOT_SIZE, height=DOT_SIZE,
                    corner_radius=DOT_SIZE // 2,
                    command=lambda p=plate_idx, v=pos: self._set_pin(p, v),
                    fg_color=ACCENT if pos == self.pins[plate_idx] else MUTED,
                    hover_color=ACCENT_HOVER if pos != self.pins[plate_idx] else ACCENT,
                    border_width=0,
                )
                dot.pack(side="left", padx=1)
                dot_row.append(dot)
            self._dot_buttons.append(dot_row)

    # ------------------------------------------------------------------
    def _set_pin(self, plate_idx: int, value: int):
        self.pins[plate_idx] = value
        for pos_idx, dot in enumerate(self._dot_buttons[plate_idx]):
            dot.configure(
                fg_color=ACCENT if (pos_idx + 1 == value) else MUTED,
                hover_color=ACCENT if (pos_idx + 1 == value) else ACCENT_HOVER,
            )

    def _set_plates(self, n: int):
        self.n_plates = n
        self._build_pin_grid()

    # ------------------------------------------------------------------
    def _solve(self):
        self.output.delete("1.0", "end")
        self._log(f"Looking up: {self.pins}\n")
        result = solve_from_pins(self.pins)

        if result["found_in_db"]:
            self._log("✓ Found in database\n")
            self._log(f"  Code: {result['code']}\n")
            self._log(f"  Pins: {result['pins']}\n\n")

        if result["solution"] is not None:
            sol = result["solution"]
            self.last_solution = sol
            self._log(f"Solution: {len(sol)} move{'s' if len(sol) != 1 else ''} "
                      f"({result['solve_ms']:.0f} ms)\n")
            self._log("─" * 30 + "\n")
            for i, (disk, direction) in enumerate(sol, 1):
                key = "A" if direction == "L" else "D"
                self._log(f"  {i:3d}. → Plate {disk + 1} → {key}\n")
            self._log("─" * 30 + "\n")
            self._log("\nClick ▶ Execute to run in-game\n")
        else:
            self.last_solution = None
            self._log(f"✗ {result['error']}\n")

    # ------------------------------------------------------------------
    def _execute(self):
        if not self.last_solution:
            self._log("\n⚠ No solution yet — click Solve first\n")
            return

        self._abort_flag.clear()
        total = len(self.last_solution)

        # Hide main, show popup with countdown
        self.root.withdraw()
        popup = ProgressPopup(total)
        popup.label.configure(text="FOCUS THE GAME", text_color="#f0c869")
        popup.hint.configure(text="")
        popup.update()

        import time as _time
        for i in range(3, 0, -1):
            popup.label.configure(text=str(i), text_color=ACCENT if i > 1 else "#e74c3c")
            popup.update()
            _time.sleep(1)

        state = {"step": 0, "done": False, "error": None}

        def _run():
            try:
                from src.automation import execute_solution_threaded
                execute_solution_threaded(
                    self.last_solution,
                    n_plates=self.n_plates,
                    abort_flag=self._abort_flag,
                    step_callback=lambda s: state.update(step=s),
                )
                state["done"] = True
            except Exception as e:
                state["error"] = str(e)
                state["done"] = True

        thread = threading.Thread(target=_run, daemon=True)
        thread.start()

        def _poll():
            if popup.aborted:
                return
            if state["error"]:
                popup.destroy()
                self.root.deiconify()
                self._log(f"✗ Error: {state['error']}\n")
                return
            if self._abort_flag.is_set():
                popup.mark_aborted()
                self.root.after(800, lambda: [popup.destroy(), self.root.deiconify()])
                self._log("\n⚠ Aborted by ESC\n")
                self._kb and self._kb.remove_hotkey("esc")
                return
            if state["done"]:
                popup.destroy()
                self.root.deiconify()
                self._log("Done ✓\n")
                self._kb and self._kb.remove_hotkey("esc")
                return

            popup.update_step(state["step"])
            self.root.after(60, _poll)

        self.root.after(300, _poll)

    # ------------------------------------------------------------------
    def _log(self, text: str):
        self.output.insert("end", text)
        self.output.see("end")

    def run(self):
        self.root.mainloop()


if __name__ == "__main__":
    LockpickOverlay().run()
