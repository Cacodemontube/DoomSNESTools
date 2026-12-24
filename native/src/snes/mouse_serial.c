#include "mouse_serial.h"
#include <string.h>
static int32_t sum(int32_t a,int32_t b){int64_t n=(int64_t)a+b;return n>32767?32767:n< -32767?-32767:(int32_t)n;}
void doom_mouse_serial_init(DoomSnesMouseSerial*m){if(!m)return;memset(m,0,sizeof(*m));m->connected=1;}
void doom_mouse_serial_connect(DoomSnesMouseSerial*m,int connected){if(!m)return;if(m->connected!=(connected!=0)){doom_mouse_serial_init(m);m->connected=connected!=0;}}
void doom_mouse_serial_feed(DoomSnesMouseSerial*m,int32_t dx,int32_t dy,unsigned buttons){if(!m||!m->connected)return;m->pending_x=sum(m->pending_x,dx);m->pending_y=sum(m->pending_y,dy);m->buttons=buttons&3;}
static uint8_t axis(int32_t count,uint8_t*sign){if(count)*sign=count<0;int32_t magnitude=count<0?-count:count;if(magnitude>127)magnitude=127;return(uint8_t)(magnitude|(*sign?128:0));}
void doom_mouse_serial_latch(DoomSnesMouseSerial*m,unsigned value){if(!m)return;unsigned next=value&1;if(m->strobe&&!next){uint8_t x=axis(m->pending_x,&m->last_x_sign),y=axis(m->pending_y,&m->last_y_sign);m->pending_x=m->pending_y=0;uint8_t flags=(uint8_t)(1|((m->sensitivity%3)<<4)|((m->buttons&3)<<6));m->packet=((uint32_t)flags<<16)|((uint32_t)y<<8)|x;m->index=0;}m->strobe=(uint8_t)next;}
unsigned doom_mouse_serial_read(DoomSnesMouseSerial*m){if(!m||!m->connected)return 0;if(m->strobe){m->sensitivity=(uint8_t)((m->sensitivity+1)%3);return 0;}if(m->index>=32)return 1;return(m->packet>>(31-m->index++))&1;}
uint16_t doom_mouse_serial_auto(DoomSnesMouseSerial*m){if(!m)return 0;doom_mouse_serial_latch(m,1);doom_mouse_serial_latch(m,0);uint16_t result=0;for(int i=0;i<16;i++)result=(uint16_t)((result<<1)|doom_mouse_serial_read(m));return result;}
