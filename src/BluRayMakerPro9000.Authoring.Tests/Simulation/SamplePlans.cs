using BluRayMakerPro9000.Authoring.Production;

namespace BluRayMakerPro9000.Authoring.Tests.Simulation
{
    /// <summary>
    /// A small plan shaped like the production disc: a still main menu, one looping film menu with Play, Chapters,
    /// Languages (radio options with a sync button), Extras, Main Menu, a label and the page-restore button, and the
    /// in-film menu.
    /// </summary>
    internal static class SamplePlans
    {
        public const int Idle = 4001;
        public const int InFilmMenu = 4002;

        /// <summary>A button with a distinct, non-overlapping 100x60 spot derived from its id.</summary>
        public static PlanButton Button(
            int id, PlanAction action, int? up = null, int? down = null, int? left = null, int? right = null,
            int? group = null, bool groupDefault = false, bool auto = false, string? name = null)
        {
            int x = (id % 10) * 150;
            int y = (id / 10 % 10) * 90;
            return new PlanButton(id, name ?? $"b{id}", x, y, 100, 60, $"img/{id}n.rgba", $"img/{id}s.rgba", $"img/{id}a.rgba",
                up ?? id, down ?? id, left ?? id, right ?? id, action, group, groupDefault, auto);
        }

        public static AuthoringPlan Film(bool inFilmMenu = true)
        {
            PlanAction None = new("none");
            return new AuthoringPlan(
                AuthoringPlan.FormatName,
                1,
                "Sample",
                "SAMPLE",
                0,
                [
                    new PlanTitle("film", "Film", "film", 2, 2, [new PlanChapter(1, 0, "One"), new PlanChapter(2, 60, "Two"), new PlanChapter(3, 120, "Three")]),
                    new PlanTitle("x-extra", "Extra", "x-extra", 1, 0, [new PlanChapter(1, 0, "Start")]),
                ],
                [
                    new PlanMenu("main", "main.264", "main.ac3", true,
                    [
                        new PlanPage(0, 0xFFFF,
                        [
                            Button(1, new PlanAction("showMenu", Menu: 1), right: 2, left: 2, name: "Film"),
                            Button(2, new PlanAction("playTitle", Title: 2), left: 1, name: "Extra"),
                        ]),
                    ]),
                    new PlanMenu("film-film", "film.264", "film.ac3", false,
                    [
                        new PlanPage(0, 0xFFFF,
                        [
                            Button(201, new PlanAction("playTitle", Title: 1), up: 205, down: 202, name: "Play"),
                            Button(202, new PlanAction("showPage", Page: 1, Button: 210), up: 201, down: 203, name: "Chapters"),
                            Button(203, new PlanAction("showPage", Page: 2, Button: 229), up: 202, down: 204, name: "Languages"),
                            Button(204, new PlanAction("showPage", Page: 3, Button: 240), up: 203, down: 205, name: "Extras"),
                            Button(205, new PlanAction("showMenu", Menu: 0, Button: 2), up: 204, down: 201, name: "Main Menu"),
                            Button(206, None, name: "label"),
                            Button(209, new PlanAction("restorePage"), auto: true, name: "restore"),
                        ]),
                        new PlanPage(1, 210,
                        [
                            Button(210, new PlanAction("playChapter", Title: 1, Chapter: 1), up: 213, down: 211, name: "chapter 1"),
                            Button(211, new PlanAction("playChapter", Title: 1, Chapter: 2), up: 210, down: 212, name: "chapter 2"),
                            Button(212, new PlanAction("playChapter", Title: 1, Chapter: 3), up: 211, down: 213, name: "chapter 3"),
                            Button(213, new PlanAction("showPage", Page: 0, Button: 202), up: 212, down: 210, name: "back"),
                        ]),
                        new PlanPage(2, 230,
                        [
                            Button(220, None, group: 1, groupDefault: true, name: "sub off: not chosen"),
                            Button(221, None, group: 1, name: "sub off: chosen"),
                            Button(222, None, group: 2, groupDefault: true, name: "sub en: not chosen"),
                            Button(223, None, group: 2, name: "sub en: chosen"),
                            Button(224, None, group: 3, groupDefault: true, name: "audio 1: not chosen"),
                            Button(225, None, group: 3, name: "audio 1: chosen"),
                            Button(226, None, group: 4, groupDefault: true, name: "audio 2: not chosen"),
                            Button(227, None, group: 4, name: "audio 2: chosen"),
                            Button(230, new PlanAction("selectOption", Register: 6, Value: 0, On: 221, Off: [222]), up: 234, down: 231, right: 232, name: "Subtitles off"),
                            Button(231, new PlanAction("selectOption", Register: 6, Value: 1, On: 223, Off: [220]), up: 230, down: 234, right: 233, name: "English"),
                            Button(232, new PlanAction("selectOption", Register: 5, Value: 1, On: 225, Off: [226]), up: 234, down: 233, left: 230, name: "Audio 1"),
                            Button(233, new PlanAction("selectOption", Register: 5, Value: 2, On: 227, Off: [224]), up: 232, down: 234, left: 231, name: "Audio 2"),
                            Button(234, new PlanAction("showPage", Page: 0, Button: 203), up: 231, down: 230, name: "back"),
                            Button(229, new PlanAction("syncOptions",
                                Options:
                                [
                                    new PlanOption(6, 0, 221, 230),
                                    new PlanOption(6, 1, 223, 231),
                                    new PlanOption(5, 1, 225),
                                    new PlanOption(5, 2, 227),
                                ],
                                Fallback: 230), auto: true, name: "sync"),
                        ]),
                        new PlanPage(3, 240,
                        [
                            Button(240, new PlanAction("playTitle", Title: 2), up: 241, down: 241, name: "extra"),
                            Button(241, new PlanAction("showPage", Page: 0, Button: 204), up: 240, down: 240, name: "back"),
                        ]),
                    ]),
                ],
                inFilmMenu
                    ? new PlanInFilmMenu(Idle, InFilmMenu, 5.0, [new PlanHint(1920, 1080, "16:9", "img/hint.rgba", 200, 60, 1600, 50)])
                    : null);
        }
    }
}
