// Minimal SDL input fixture for Mono CI only. Never ship this library.
int SDL_InitSubSystem(unsigned flags){return 0;}
int SDL_SetHint(char*a,char*b){return 1;}
int SDL_NumJoysticks(){return 2;}
int SDL_JoystickGetDeviceInstanceID(int i){return i+11;}
int SDL_GameControllerTypeForIndex(int i){return i?7:4;}
void *SDL_GameControllerOpen(int i){return (void*)42;}
void SDL_GameControllerClose(void*p){}
int SDL_GameControllerGetAttached(void*p){return 1;}
void SDL_GameControllerUpdate(){}
short SDL_GameControllerGetAxis(void*p,int i){short a[]={32767,0,0,-32768,0,32767};return a[i];}
unsigned char SDL_GameControllerGetButton(void*p,int i){return i==0 || i==10;}
int SDL_GameControllerEventState(int i){return 0;}
int SDL_JoystickEventState(int i){return 0;}
