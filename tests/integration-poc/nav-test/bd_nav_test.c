/*
 * P-04 navigation walk-through against libbluray (HDMV mode, no video decoding).
 *
 * hdmv_test only reads to the end and cannot press keys, so this client drives the PoC disc the way a remote
 * would: it reads the stream with bd_read_ext(), sends keys with bd_user_input() / bd_menu_call(), logs every
 * event, checks a scripted list of expectations, and renders the IG plane from libbluray's own overlay
 * callbacks (decoded RLE + palette) to PPM files as "screenshots" of what the player would draw.
 *
 * The selected button is not readable through the public API (PSR10 is internal), so selection is checked by
 * behaviour: pressing ENTER without moving must start the title of the button expected to be selected.
 *
 * Build (WSL):  gcc -O2 -Wall -o bd_nav_test bd_nav_test.c -I/opt/libbluray/include -L/opt/libbluray/lib/x86_64-linux-gnu -lbluray
 * Run:          bd_nav_test <disc root or ISO> <snapshot dir>
 */
#include <inttypes.h>
#include <stdarg.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

#include <libbluray/bluray.h>
#include <libbluray/keys.h>
#include <libbluray/overlay.h>

#define PLANE_W 1920
#define PLANE_H 1080
#define READ_SIZE (6144 * 32)
#define MAX_READS 200000

static BLURAY *bd;
static const char *snap_dir;
static uint32_t plane[PLANE_W * PLANE_H]; /* ARGB */
static int flushes;
static int draws_since_flush;
static int last_draw_count;

static int cur_title = -1, cur_playlist = -1, cur_chapter = -1, still_on, menu_on;
static int last_sound = -1, sound_count, end_of_title_count;
static int passes, failures;

static void report(int ok, const char *fmt, ...)
{
    va_list ap;
    va_start(ap, fmt);
    printf("%s ", ok ? "PASS" : "FAIL");
    vprintf(fmt, ap);
    printf("\n");
    va_end(ap);
    if (ok) passes++; else failures++;
}

/* ---- IG plane rendering ---------------------------------------------------------------------------------- */

static uint32_t ycrcb_to_argb(BD_PG_PALETTE_ENTRY e)
{
    /* BT.709 limited range (the palette was written with BT.709 for HD). */
    double y = 1.164383 * (e.Y - 16), cr = e.Cr - 128.0, cb = e.Cb - 128.0;
    double r = y + 1.792741 * cr, g = y - 0.213249 * cb - 0.532909 * cr, b = y + 2.112402 * cb;
    int ri = r < 0 ? 0 : r > 255 ? 255 : (int)(r + 0.5);
    int gi = g < 0 ? 0 : g > 255 ? 255 : (int)(g + 0.5);
    int bi = b < 0 ? 0 : b > 255 ? 255 : (int)(b + 0.5);
    return ((uint32_t)e.T << 24) | (ri << 16) | (gi << 8) | bi;
}

static void clear_rect(int x0, int y0, int w, int h)
{
    for (int y = y0; y < y0 + h && y < PLANE_H; y++)
        for (int x = x0; x < x0 + w && x < PLANE_W; x++)
            plane[y * PLANE_W + x] = 0;
}

static void overlay_cb(void *handle, const BD_OVERLAY *const ov)
{
    (void)handle;
    if (!ov || ov->plane != BD_OVERLAY_IG) return;
    switch (ov->cmd) {
    case BD_OVERLAY_INIT:
    case BD_OVERLAY_CLEAR:
    case BD_OVERLAY_HIDE:
    case BD_OVERLAY_CLOSE:
        memset(plane, 0, sizeof(plane));
        break;
    case BD_OVERLAY_WIPE:
        clear_rect(ov->x, ov->y, ov->w, ov->h);
        break;
    case BD_OVERLAY_DRAW:
        if (ov->img && ov->palette) {
            const BD_PG_RLE_ELEM *e = ov->img;
            int x = 0, y = 0;
            while (y < ov->h) {
                if (e->len == 0) { /* end of line */
                    x = 0; y++; e++;
                    continue;
                }
                uint32_t argb = ycrcb_to_argb(ov->palette[e->color]);
                for (int i = 0; i < e->len && x < ov->w; i++, x++) {
                    int px = ov->x + x, py = ov->y + y;
                    if (px < PLANE_W && py < PLANE_H) plane[py * PLANE_W + px] = argb;
                }
                e++;
            }
        }
        draws_since_flush++;
        break;
    case BD_OVERLAY_FLUSH:
        flushes++;
        last_draw_count = draws_since_flush;
        draws_since_flush = 0;
        break;
    }
}

static void snapshot(const char *name)
{
    char path[1024];
    snprintf(path, sizeof(path), "%s/%s.ppm", snap_dir, name);
    FILE *f = fopen(path, "wb");
    if (!f) { printf("     (cannot write %s)\n", path); return; }
    fprintf(f, "P6\n%d %d\n255\n", PLANE_W, PLANE_H);
    for (int i = 0; i < PLANE_W * PLANE_H; i++) {
        uint32_t p = plane[i];
        int a = p >> 24, x = i % PLANE_W, y = i / PLANE_W;
        int bg = ((x / 32 + y / 32) & 1) ? 48 : 32; /* dark checkerboard = "no video" */
        unsigned char rgb[3] = {
            (unsigned char)((((p >> 16) & 255) * a + bg * (255 - a)) / 255),
            (unsigned char)((((p >> 8) & 255) * a + bg * (255 - a)) / 255),
            (unsigned char)(((p & 255) * a + bg * (255 - a)) / 255),
        };
        fwrite(rgb, 1, 3, f);
    }
    fclose(f);
    printf("     snapshot %s\n", path);

    /* Same plane with alpha (PAM RGB_ALPHA) for compositing over decoded video frames. */
    snprintf(path, sizeof(path), "%s/%s.pam", snap_dir, name);
    f = fopen(path, "wb");
    if (!f) return;
    fprintf(f, "P7\nWIDTH %d\nHEIGHT %d\nDEPTH 4\nMAXVAL 255\nTUPLTYPE RGB_ALPHA\nENDHDR\n", PLANE_W, PLANE_H);
    for (int i = 0; i < PLANE_W * PLANE_H; i++) {
        uint32_t p = plane[i];
        unsigned char rgba[4] = { (unsigned char)(p >> 16), (unsigned char)(p >> 8), (unsigned char)p, (unsigned char)(p >> 24) };
        fwrite(rgba, 1, 4, f);
    }
    fclose(f);
}

/* ---- event pump ------------------------------------------------------------------------------------------ */

static void on_event(const BD_EVENT *ev)
{
    switch (ev->event) {
    case BD_EVENT_TITLE: cur_title = (int)ev->param; break;
    case BD_EVENT_PLAYLIST: cur_playlist = (int)ev->param; cur_chapter = -1; break;
    case BD_EVENT_CHAPTER: cur_chapter = (int)ev->param; break;
    case BD_EVENT_STILL: still_on = (int)ev->param; break;
    case BD_EVENT_MENU: menu_on = (int)ev->param; break;
    case BD_EVENT_SOUND_EFFECT: last_sound = (int)ev->param; sound_count++; break;
    case BD_EVENT_END_OF_TITLE: end_of_title_count++; break;
    case BD_EVENT_ERROR:
    case BD_EVENT_READ_ERROR:
    case BD_EVENT_ENCRYPTED:
        report(0, "error event %s(%u)", bd_event_name(ev->event), ev->param);
        break;
    default: break;
    }
    if (ev->event != BD_EVENT_NONE && ev->event != BD_EVENT_IDLE && ev->event != BD_EVENT_PLAYMARK
        && ev->event != BD_EVENT_DISCONTINUITY && ev->event != BD_EVENT_UO_MASK_CHANGED
        && ev->event != BD_EVENT_KEY_INTEREST_TABLE)
        printf("     event %-20s %u\n", bd_event_name(ev->event), ev->param);
}

typedef int (*cond_f)(int arg);

static int c_playlist(int pl) { return cur_playlist == pl; }
static int c_menu_ready(int pl) { return cur_playlist == pl && flushes > 0 && last_draw_count > 0; }
static int c_chapter(int ch) { return cur_chapter == ch; }
static int c_sound(int id) { return sound_count > 0 && last_sound == id; }

/* Reads until cond(arg) holds; returns bytes read or -1 on timeout. */
static long pump(cond_f cond, int arg, long max_bytes)
{
    static unsigned char buf[READ_SIZE];
    long total = 0;
    for (int i = 0; i < MAX_READS; i++) {
        BD_EVENT ev;
        while (bd_get_event(bd, &ev)) {
            on_event(&ev);
        }
        if (cond(arg)) return total;
        int n = bd_read_ext(bd, buf, sizeof(buf), &ev);
        if (n < 0) { report(0, "bd_read_ext failed"); return -1; }
        if (n == 0) on_event(&ev);
        while (n == 0 && ev.event != BD_EVENT_NONE && bd_get_event(bd, &ev)) on_event(&ev);
        total += n;
        if (cond(arg)) return total;
        if (total > max_bytes) break;
    }
    return -1;
}

static void expect(const char *what, cond_f cond, int arg, long max_bytes)
{
    long r = pump(cond, arg, max_bytes);
    report(r >= 0, "%s (title %d, playlist %d, read %ld bytes)", what, cur_title, cur_playlist, r);
}

static void key(uint32_t k, const char *name)
{
    printf("  -> key %s\n", name);
    sound_count = 0;
    if (bd_user_input(bd, -1, k) < 0) report(0, "bd_user_input(%s) rejected", name);
}

static void wait_menu(int playlist, const char *name)
{
    flushes = 0;
    last_draw_count = 0;
    expect(name, c_menu_ready, playlist, 64L << 20);
    snapshot(name);
}

/* Moves the selection with the mouse (bd_mouse_select) to the button under (x, y). */
static void point(uint16_t x, uint16_t y, const char *name)
{
    printf("  -> mouse over %s at (%u, %u)\n", name, x, y);
    sound_count = 0;
    int r = bd_mouse_select(bd, -1, x, y);
    report(r >= 0, "bd_mouse_select over %s (%d)", name, r);
    pump(c_sound, 0, 1L << 20);
}

/* Presses ENTER and checks the playlist that starts, i.e. which button was selected. */
static void enter_expect_playlist(int playlist, const char *meaning)
{
    key(BD_VK_ENTER, "ENTER");
    char what[256];
    snprintf(what, sizeof(what), "ENTER plays %05d.mpls (%s)", playlist, meaning);
    expect(what, c_playlist, playlist, 8L << 20);
}

int main(int argc, char **argv)
{
    if (argc != 3) { fprintf(stderr, "usage: %s <disc> <snapshot dir>\n", argv[0]); return 2; }
    snap_dir = argv[2];
    bd = bd_open(argv[1], NULL);
    if (!bd) { printf("FAIL bd_open\n"); return 1; }
    bd_set_player_setting_str(bd, BLURAY_PLAYER_SETTING_MENU_LANG, "eng");
    bd_register_overlay_proc(bd, NULL, overlay_cb);
    if (!bd_play(bd)) { printf("FAIL bd_play\n"); return 1; }
    setvbuf(stdout, NULL, _IOLBF, 0);

    printf("== 1. FirstPlay reaches the main menu\n");
    wait_menu(10, "01-main-menu");
    report(cur_title == 0, "main menu runs as the top menu title (title %d)", cur_title);

    printf("== 2. Button 1 (Play Title 1) is selected first; select sounds play on DOWN\n");
    key(BD_VK_DOWN, "DOWN");
    expect("selection sound 0 after DOWN", c_sound, 0, 1L << 20);
    flushes = 0;
    pump(c_menu_ready, 10, 1L << 20);
    snapshot("02-main-menu-title2-selected");
    key(BD_VK_UP, "UP");
    expect("selection sound 0 after UP", c_sound, 0, 1L << 20);
    sound_count = 0;
    key(BD_VK_ENTER, "ENTER");
    expect("activation sound 1", c_sound, 1, 1L << 20);
    expect("ENTER on button 1 plays 00001.mpls (title 1)", c_playlist, 1, 8L << 20);
    report(cur_title == 1, "title event 1 (title %d)", cur_title);

    printf("== 3. Title 1 plays to its end and returns to the main menu with button 1 kept\n");
    wait_menu(10, "03-main-menu-after-title1");
    enter_expect_playlist(1, "button 1 still selected after return");
    printf("   Top Menu key (Menu Call) during the title\n");
    printf("  -> bd_menu_call\n");
    report(bd_menu_call(bd, -1) > 0, "bd_menu_call accepted in title 1");
    wait_menu(10, "04-main-menu-after-menu-call");

    printf("== 4. Title 2 via DOWN + ENTER, then return selects button 2\n");
    key(BD_VK_DOWN, "DOWN");
    pump(c_sound, 0, 1L << 20);
    enter_expect_playlist(2, "button 2");
    wait_menu(10, "05-main-menu-after-title2");
    enter_expect_playlist(2, "button 2 still selected after return");
    wait_menu(10, "06-main-menu-again");

    printf("== 5. Selection survives the motion-menu loop (15 s clip read past its end twice)\n");
    key(BD_VK_DOWN, "DOWN");
    pump(c_sound, 0, 1L << 20);
    int loops_before = 0;
    {
        /* Read ~2 loops of the 10.3 MB clip while counting PLAYLIST events. */
        long read = 0;
        int seen = 0;
        while (read < 24L << 20) {
            int before = cur_playlist;
            cur_playlist = -1;
            long r = pump(c_playlist, 10, 12L << 20);
            if (r < 0) { cur_playlist = before; break; }
            read += r + 1;
            seen++;
            if (seen >= 2) break;
        }
        loops_before = seen;
    }
    report(loops_before >= 2, "menu playlist restarted %d times while idle", loops_before);
    wait_menu(10, "07-main-menu-after-loop");
    key(BD_VK_ENTER, "ENTER");
    expect("button 3 (Chapters) kept across loops -> chapter menu 00011.mpls", c_playlist, 11, 8L << 20);

    printf("== 6. Chapter menu (still), page 0: chapter 3 of title 1\n");
    wait_menu(11, "08-chapter-menu-page0");
    printf("     still state %d (informational)\n", still_on);
    key(BD_VK_DOWN, "DOWN");
    pump(c_sound, 0, 1L << 20);
    key(BD_VK_DOWN, "DOWN");
    pump(c_sound, 0, 1L << 20);
    enter_expect_playlist(1, "chapter 3 of title 1");
    expect("playback starts at chapter 3", c_chapter, 3, 4L << 20);
    wait_menu(11, "09-chapter-menu-after-chapter3");
    enter_expect_playlist(1, "button 12 (chapter 3) still selected after return");
    expect("playback starts at chapter 3 again", c_chapter, 3, 4L << 20);
    wait_menu(11, "10-chapter-menu-again");

    printf("== 7. Page switch to page 1 (title 2 chapters), chapter 4 of title 2, return lands on Next page\n");
    point(960, 300 + 4 * 95 + 36, "Next page (button 14)");
    key(BD_VK_ENTER, "ENTER");
    flushes = 0;
    last_draw_count = 0;
    expect("page 1 drawn", c_menu_ready, 11, 1L << 20);
    snapshot("11-chapter-menu-page1");
    key(BD_VK_UP, "UP"); /* 20 (selected by SetButtonPage) wraps to 25 (Main menu) */
    pump(c_sound, 0, 1L << 20);
    key(BD_VK_UP, "UP"); /* 24 (Previous page) */
    pump(c_sound, 0, 1L << 20);
    key(BD_VK_UP, "UP"); /* 23 (chapter 4) */
    pump(c_sound, 0, 1L << 20);
    enter_expect_playlist(2, "chapter 4 of title 2");
    expect("playback starts at chapter 4", c_chapter, 4, 4L << 20);
    wait_menu(11, "12-chapter-menu-after-t2c4");
    key(BD_VK_ENTER, "ENTER (expected: Next page remembered)");
    flushes = 0;
    last_draw_count = 0;
    expect("page 1 drawn again", c_menu_ready, 11, 1L << 20);
    snapshot("13-chapter-menu-page1-again");
    enter_expect_playlist(2, "button 20 = chapter 1 of title 2, preselected by the page switch");
    expect("playback starts at chapter 1", c_chapter, 1, 4L << 20);
    wait_menu(11, "14-chapter-menu-after-t2c1");

    printf("== 8. Chapter menu -> main menu (Chapters preselected) -> Play All chains both titles\n");
    point(960, 300 + 5 * 95 + 36, "Main menu (button 15)");
    enter_expect_playlist(10, "back to the main menu");
    wait_menu(10, "15-main-menu-from-chapters");
    enter_expect_playlist(11, "button 3 (Chapters) preselected by ShowMenu");
    wait_menu(11, "16-chapter-menu");
    point(960, 300 + 5 * 95 + 36, "Main menu (button 15)");
    enter_expect_playlist(10, "back to the main menu");
    wait_menu(10, "17-main-menu");
    point(960, 480 + 3 * 100 + 40, "Play All (button 4)");
    enter_expect_playlist(1, "Play All starts title 1");
    report(cur_title == 1, "title event 1 (title %d)", cur_title);
    expect("Play All continues with title 2", c_playlist, 2, 64L << 20);
    report(cur_title == 2, "title event 2 (title %d)", cur_title);
    wait_menu(10, "18-main-menu-after-play-all");
    enter_expect_playlist(1, "button 4 (Play All) kept after return");

    bd_close(bd);
    printf("\nSUMMARY: %d passed, %d failed\n", passes, failures);
    return failures ? 1 : 0;
}
