#ifndef DOOMSNES_MOUSE_SERIAL_H
#define DOOMSNES_MOUSE_SERIAL_H
#include <stdint.h>
/* Portable device primitive; the preview controller bus is not wired yet.
 * Inputs are device counts, already scaled by the host. Ball acceleration,
 * electrical edge delays and power-on microcontroller quirks are not modeled.
 * Protocol references: https://snes.nesdev.org/wiki/Mouse and Anomie's register
 * documentation. No third-party implementation code is included. */
typedef struct DoomSnesMouseSerial {
 int32_t pending_x,pending_y;
 uint32_t packet;
 uint8_t buttons,sensitivity,strobe,index,connected,last_x_sign,last_y_sign;
} DoomSnesMouseSerial;
void doom_mouse_serial_init(DoomSnesMouseSerial *m);
void doom_mouse_serial_connect(DoomSnesMouseSerial *m,int connected);
void doom_mouse_serial_feed(DoomSnesMouseSerial *m,int32_t dx,int32_t dy,unsigned buttons);
void doom_mouse_serial_latch(DoomSnesMouseSerial *m,unsigned value);
unsigned doom_mouse_serial_read(DoomSnesMouseSerial *m);
/* Latch then clock the first16bits; manual reads continue with Y then X. */
uint16_t doom_mouse_serial_auto(DoomSnesMouseSerial *m);
#endif
