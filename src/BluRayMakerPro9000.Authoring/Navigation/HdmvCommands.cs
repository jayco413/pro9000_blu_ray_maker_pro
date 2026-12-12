namespace BluRayMakerPro9000.Authoring.Navigation
{
    /// <summary>
    /// Factory for canonical HDMV navigation commands.
    /// </summary>
    /// <remarks>
    /// Opcode numbers: libbluray <c>hdmv/hdmv_insn.h</c>; semantics: <c>hdmv/hdmv_vm.c</c>; summarised in
    /// docs/research/hdmv-navigation.md section 2. Every command carries exactly the operand count its opcode
    /// uses, reserved bits zero and I-flags only on used operands (section 6: hardware players are stricter than
    /// libbluray, so commands are kept canonical).
    /// </remarks>
    public static class HdmvCommands
    {
        private const int GroupBranch = 0;
        private const int GroupCompare = 1;
        private const int GroupSet = 2;

        private const int BranchGoto = 0;
        private const int BranchJump = 1;
        private const int BranchPlay = 2;

        private const int SetArithmetic = 0;
        private const int SetSystem = 1;

        // ---- BRANCH / GOTO (sub-group 0) ----

        /// <summary>NOP: does nothing.</summary>
        public static HdmvCommand Nop() => Branch(0, BranchGoto, 0);

        /// <summary>GoTo: continue at command index <paramref name="commandIndex"/> of the current object.</summary>
        public static HdmvCommand Goto(uint commandIndex) => Branch(1, BranchGoto, 1, HdmvOperand.Immediate(commandIndex));

        /// <summary>Break: ends the current movie object or button command list.</summary>
        public static HdmvCommand Break() => Branch(0, BranchGoto, 2);

        // ---- BRANCH / JUMP (sub-group 1) ----

        /// <summary>JumpObject: runs movie object <paramref name="movieObjectId"/> from its first command.</summary>
        public static HdmvCommand JumpObject(HdmvOperand movieObjectId) => Branch(1, BranchJump, 0, movieObjectId);

        /// <summary>JumpObject with an immediate movie object id.</summary>
        public static HdmvCommand JumpObject(uint movieObjectId) => JumpObject(HdmvOperand.Immediate(movieObjectId));

        /// <summary>
        /// JumpTitle: starts index title <paramref name="title"/>; 0 = TopMenu, 0xFFFF = FirstPlay
        /// (libbluray <c>hdmv_vm.c</c> <c>_jump_title</c>).
        /// </summary>
        public static HdmvCommand JumpTitle(HdmvOperand title) => Branch(1, BranchJump, 1, title);

        /// <summary>JumpTitle with an immediate title number.</summary>
        public static HdmvCommand JumpTitle(uint title) => JumpTitle(HdmvOperand.Immediate(title));

        /// <summary>CallObject: suspends the current object (PSR backup) and runs another.</summary>
        public static HdmvCommand CallObject(HdmvOperand movieObjectId) => Branch(1, BranchJump, 2, movieObjectId);

        /// <summary>CallTitle: suspends the current object and starts a title.</summary>
        public static HdmvCommand CallTitle(HdmvOperand title) => Branch(1, BranchJump, 3, title);

        /// <summary>Resume: returns to the suspended object and restores the backed-up PSRs.</summary>
        public static HdmvCommand Resume() => Branch(0, BranchJump, 4);

        // ---- BRANCH / PLAY (sub-group 2) ----

        /// <summary>
        /// PlayPL: plays playlist <paramref name="playlist"/> (its mpls number); the object continues at the next
        /// command when the playlist ends. Not allowed in IG button commands (libbluray rejects it).
        /// </summary>
        public static HdmvCommand PlayPlaylist(HdmvOperand playlist) => Branch(1, BranchPlay, 0, playlist);

        /// <summary>PlayPL with an immediate playlist number.</summary>
        public static HdmvCommand PlayPlaylist(uint playlist) => PlayPlaylist(HdmvOperand.Immediate(playlist));

        /// <summary>PlayPLatPlayItem: plays a playlist from PlayItem <paramref name="playItem"/> (0-based).</summary>
        public static HdmvCommand PlayPlaylistAtPlayItem(HdmvOperand playlist, HdmvOperand playItem)
            => Branch(2, BranchPlay, 1, playlist, playItem);

        /// <summary>
        /// PlayPLatMark: plays a playlist from mark <paramref name="mark"/>, 0-based over all PlayListMarks
        /// (libbluray <c>bluray.c</c> uses the full mark list, not chapter numbers).
        /// </summary>
        public static HdmvCommand PlayPlaylistAtMark(HdmvOperand playlist, HdmvOperand mark)
            => Branch(2, BranchPlay, 2, playlist, mark);

        /// <summary>TerminatePL: stops the playlist and resumes the movie object after its PlayPL (IG only).</summary>
        public static HdmvCommand TerminatePlaylist() => Branch(0, BranchPlay, 3);

        /// <summary>LinkPI: seeks to a PlayItem of the current playlist (IG only).</summary>
        public static HdmvCommand LinkPlayItem(HdmvOperand playItem) => Branch(1, BranchPlay, 4, playItem);

        /// <summary>LinkMK: seeks to a mark of the current playlist, 0-based over all marks (IG only).</summary>
        public static HdmvCommand LinkMark(HdmvOperand mark) => Branch(1, BranchPlay, 5, mark);

        // ---- COMPARE (group 1): the next command runs only if the condition holds ----

        /// <summary>BC: true if every bit of <paramref name="right"/> is set in <paramref name="left"/>.</summary>
        public static HdmvCommand BitCompare(HdmvOperand left, HdmvOperand right) => Compare(1, left, right);

        /// <summary>EQ: true if left == right (unsigned).</summary>
        public static HdmvCommand Equal(HdmvOperand left, HdmvOperand right) => Compare(2, left, right);

        /// <summary>NE: true if left != right.</summary>
        public static HdmvCommand NotEqual(HdmvOperand left, HdmvOperand right) => Compare(3, left, right);

        /// <summary>GE: true if left &gt;= right (unsigned).</summary>
        public static HdmvCommand GreaterOrEqual(HdmvOperand left, HdmvOperand right) => Compare(4, left, right);

        /// <summary>GT: true if left &gt; right (unsigned).</summary>
        public static HdmvCommand Greater(HdmvOperand left, HdmvOperand right) => Compare(5, left, right);

        /// <summary>LE: true if left &lt;= right (unsigned).</summary>
        public static HdmvCommand LessOrEqual(HdmvOperand left, HdmvOperand right) => Compare(6, left, right);

        /// <summary>LT: true if left &lt; right (unsigned).</summary>
        public static HdmvCommand Less(HdmvOperand left, HdmvOperand right) => Compare(7, left, right);

        // ---- SET / arithmetic (sub-group 0): the result is stored in the destination GPR ----

        /// <summary>Move: dst = src.</summary>
        public static HdmvCommand Move(HdmvOperand destination, HdmvOperand source) => Arithmetic(1, destination, source);

        /// <summary>Move an immediate into GPR <paramref name="gpr"/>.</summary>
        public static HdmvCommand Move(int gpr, uint value) => Move(HdmvOperand.Gpr(gpr), HdmvOperand.Immediate(value));

        /// <summary>Swap: exchanges two registers.</summary>
        public static HdmvCommand Swap(HdmvOperand destination, HdmvOperand source) => Arithmetic(2, destination, source);

        /// <summary>Add (saturating).</summary>
        public static HdmvCommand Add(HdmvOperand destination, HdmvOperand source) => Arithmetic(3, destination, source);

        /// <summary>Sub (floors at 0).</summary>
        public static HdmvCommand Subtract(HdmvOperand destination, HdmvOperand source) => Arithmetic(4, destination, source);

        /// <summary>Mul (saturating).</summary>
        public static HdmvCommand Multiply(HdmvOperand destination, HdmvOperand source) => Arithmetic(5, destination, source);

        /// <summary>Div (division by 0 gives 0xFFFFFFFF).</summary>
        public static HdmvCommand Divide(HdmvOperand destination, HdmvOperand source) => Arithmetic(6, destination, source);

        /// <summary>Mod (modulo 0 gives 0xFFFFFFFF).</summary>
        public static HdmvCommand Modulo(HdmvOperand destination, HdmvOperand source) => Arithmetic(7, destination, source);

        /// <summary>Rnd: dst = random value in 1..src.</summary>
        public static HdmvCommand Random(HdmvOperand destination, HdmvOperand source) => Arithmetic(8, destination, source);

        /// <summary>And.</summary>
        public static HdmvCommand And(HdmvOperand destination, HdmvOperand source) => Arithmetic(9, destination, source);

        /// <summary>Or.</summary>
        public static HdmvCommand Or(HdmvOperand destination, HdmvOperand source) => Arithmetic(10, destination, source);

        /// <summary>Xor.</summary>
        public static HdmvCommand Xor(HdmvOperand destination, HdmvOperand source) => Arithmetic(11, destination, source);

        /// <summary>BitSet: dst |= 1 &lt;&lt; src.</summary>
        public static HdmvCommand BitSet(HdmvOperand destination, HdmvOperand source) => Arithmetic(12, destination, source);

        /// <summary>BitClr: dst &amp;= ~(1 &lt;&lt; src).</summary>
        public static HdmvCommand BitClear(HdmvOperand destination, HdmvOperand source) => Arithmetic(13, destination, source);

        /// <summary>ShiftLeft.</summary>
        public static HdmvCommand ShiftLeft(HdmvOperand destination, HdmvOperand source) => Arithmetic(14, destination, source);

        /// <summary>ShiftRight.</summary>
        public static HdmvCommand ShiftRight(HdmvOperand destination, HdmvOperand source) => Arithmetic(15, destination, source);

        // ---- SET / SetSystem (sub-group 1) ----

        /// <summary>
        /// SetStream with immediate stream numbers (hdmv-navigation.md section 2.5). Pass null to leave a
        /// stream unchanged.
        /// </summary>
        /// <param name="primaryAudio">1-based primary audio STN number (to PSR1), or null.</param>
        /// <param name="pgTextSt">1-based PG/TextST STN number (to PSR2), or null.</param>
        /// <param name="pgDisplay">Subtitle display flag (PSR2 bit 31).</param>
        /// <param name="ig">1-based IG STN number (to PSR0), or null.</param>
        /// <param name="angle">Angle number (to PSR3), or null.</param>
        public static HdmvCommand SetStream(int? primaryAudio, int? pgTextSt, bool pgDisplay, int? ig, int? angle)
        {
            uint op1 = 0;
            if (primaryAudio is int audio)
            {
                op1 |= 0x80000000u | ((uint)RequireRange(audio, 0xFFF, nameof(primaryAudio)) << 16);
            }

            if (pgTextSt is int pg)
            {
                op1 |= 0x8000u | (uint)RequireRange(pg, 0xFFF, nameof(pgTextSt));
            }

            if (pgDisplay)
            {
                op1 |= 0x4000u;
            }

            uint op2 = 0;
            if (ig is int igStream)
            {
                op2 |= 0x80000000u | ((uint)RequireRange(igStream, 0xFF, nameof(ig)) << 16);
            }

            if (angle is int angleNumber)
            {
                op2 |= 0x8000u | (uint)RequireRange(angleNumber, 0xFF, nameof(angle));
            }

            return SetSystemCommand(2, 1, HdmvOperand.Immediate(op1), HdmvOperand.Immediate(op2));
        }

        /// <summary>
        /// SetNVTimer: after <paramref name="seconds"/> (0 cancels, at most 300) the player jumps to the movie
        /// object. libbluray does not implement the expiry (hdmv-navigation.md section 6).
        /// </summary>
        public static HdmvCommand SetNavigationTimer(uint movieObjectId, uint seconds)
        {
            if (seconds > 300)
            {
                throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "The navigation timer is limited to 300 s.");
            }

            return SetSystemCommand(2, 2, HdmvOperand.Immediate(movieObjectId & 0xFFFF), HdmvOperand.Immediate(seconds));
        }

        /// <summary>
        /// SetButtonPage with immediates (hdmv-navigation.md section 2.6). In a movie object it presets PSR10 /
        /// PSR11; in a button it changes the page and/or selected button and ends the button's command list.
        /// </summary>
        /// <param name="buttonId">Button to select, or null to keep the selection.</param>
        /// <param name="pageId">Page to show, or null to stay on the page.</param>
        /// <param name="skipOutEffects">True to skip the old page's out-effects (op2 bit 30).</param>
        public static HdmvCommand SetButtonPage(int? buttonId, int? pageId, bool skipOutEffects = false)
        {
            uint op1 = buttonId is int button ? 0x80000000u | (uint)RequireRange(button, 0xFFFF, nameof(buttonId)) : 0;
            uint op2 = pageId is int page ? 0x80000000u | (uint)RequireRange(page, 0xFE, nameof(pageId)) : 0;
            if (skipOutEffects)
            {
                op2 |= 0x40000000u;
            }

            return SetSystemCommand(2, 3, HdmvOperand.Immediate(op1), HdmvOperand.Immediate(op2));
        }

        /// <summary>
        /// SetButtonPage selecting the button whose id is held in GPR <paramref name="buttonGpr"/> (register
        /// mode: the flag stays in bit 31, the GPR number in bits 11..0; libbluray <c>_read_setbuttonpage_reg</c>).
        /// The page is left unchanged.
        /// </summary>
        public static HdmvCommand SetButtonFromRegister(int buttonGpr)
        {
            uint op1 = 0x80000000u | (uint)RequireRange(buttonGpr, 0xFFF, nameof(buttonGpr));
            return SetSystemCommand(2, 3, new HdmvOperand(op1, false), HdmvOperand.Immediate(0));
        }

        /// <summary>
        /// SetButtonPage with both the button id and the page id taken from GPRs (register mode on both operands:
        /// flag in bit 31, GPR number in bits 11..0; libbluray <c>_read_setbuttonpage_reg</c> keeps the flags and
        /// reads the value from the register).
        /// </summary>
        public static HdmvCommand SetButtonPageFromRegisters(int buttonGpr, int pageGpr)
        {
            uint op1 = 0x80000000u | (uint)RequireRange(buttonGpr, 0xFFF, nameof(buttonGpr));
            uint op2 = 0x80000000u | (uint)RequireRange(pageGpr, 0xFFF, nameof(pageGpr));
            return SetSystemCommand(2, 3, new HdmvOperand(op1, false), new HdmvOperand(op2, false));
        }

        /// <summary>EnableButton (IG only; ignored in movie objects).</summary>
        public static HdmvCommand EnableButton(int buttonId)
            => SetSystemCommand(1, 4, HdmvOperand.Immediate((uint)RequireRange(buttonId, 0xFFFF, nameof(buttonId))));

        /// <summary>DisableButton (IG only).</summary>
        public static HdmvCommand DisableButton(int buttonId)
            => SetSystemCommand(1, 5, HdmvOperand.Immediate((uint)RequireRange(buttonId, 0xFFFF, nameof(buttonId))));

        /// <summary>PopUpMenuOff: hides a pop-up menu (IG only).</summary>
        public static HdmvCommand PopUpMenuOff() => SetSystemCommand(0, 7);

        /// <summary>StillOn: pauses presentation (IG only).</summary>
        public static HdmvCommand StillOn() => SetSystemCommand(0, 8);

        /// <summary>StillOff: ends a still started by StillOn (IG only).</summary>
        public static HdmvCommand StillOff() => SetSystemCommand(0, 9);

        private static HdmvCommand Branch(
            int operandCount, int subGroup, int option, HdmvOperand? destination = null, HdmvOperand? source = null)
        {
            return new HdmvCommand(
                operandCount, GroupBranch, subGroup, option, 0, 0,
                destination ?? HdmvOperand.None, source ?? HdmvOperand.None);
        }

        private static HdmvCommand Compare(int option, HdmvOperand left, HdmvOperand right)
        {
            return new HdmvCommand(2, GroupCompare, 0, 0, option, 0, left, right);
        }

        private static HdmvCommand Arithmetic(int option, HdmvOperand destination, HdmvOperand source)
        {
            if (destination.IsImmediate || (destination.Value & 0x80000000u) != 0)
            {
                // libbluray _store_reg refuses immediates and PSRs as destinations (hdmv-navigation.md 2.3).
                throw new ArgumentException("The destination of a SET command must be a GPR.", nameof(destination));
            }

            return new HdmvCommand(2, GroupSet, SetArithmetic, 0, 0, option, destination, source);
        }

        private static HdmvCommand SetSystemCommand(
            int operandCount, int option, HdmvOperand? destination = null, HdmvOperand? source = null)
        {
            return new HdmvCommand(
                operandCount, GroupSet, SetSystem, 0, 0, option,
                destination ?? HdmvOperand.None, source ?? HdmvOperand.None);
        }

        private static int RequireRange(int value, int max, string name)
        {
            if (value < 0 || value > max)
            {
                throw new ArgumentOutOfRangeException(name, value, $"Must be 0..{max}.");
            }

            return value;
        }
    }
}
