// Optional Win32 host-backdrop backend. Application-owned HWNDs and surfaces
// only; no desktop readback, accent-policy calls or global system changes.
#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include <windows.h>
#include <dwmapi.h>
#include <DispatcherQueue.h>
#include <d3d11.h>
#include <dxgi1_2.h>
#include <d2d1_1.h>
#include <windows.ui.composition.interop.h>
#include <winrt/Windows.Foundation.h>
#include <winrt/Windows.Foundation.Numerics.h>
#include <winrt/Windows.System.h>
#include <winrt/Windows.UI.Composition.h>
#include <winrt/Windows.UI.Composition.Desktop.h>
#include <winrt/Windows.Graphics.DirectX.h>
#include <array>
#include <memory>
#include <atomic>
#include <new>
namespace comp=winrt::Windows::UI::Composition;
namespace numerics=winrt::Windows::Foundation::Numerics;
namespace abi=ABI::Windows::UI::Composition;
using winrt::check_hresult;
static std::atomic<unsigned> live_windows{0};
// One dispatcher per UI thread, retained for that thread's process lifetime.
// Each window's target, compositor, brushes, texture and D3D/D2D devices are
// released by Destroy. Repeated theme switching does not allocate dispatchers.
struct ThreadQueue {
 winrt::Windows::System::DispatcherQueueController controller{nullptr};
 ThreadQueue(){winrt::init_apartment(winrt::apartment_type::single_threaded);if(!winrt::Windows::System::DispatcherQueue::GetForCurrentThread()){DispatcherQueueOptions options{sizeof(options),DQTYPE_THREAD_CURRENT,DQTAT_COM_NONE};check_hresult(CreateDispatcherQueueController(options,reinterpret_cast<PDISPATCHERQUEUECONTROLLER*>(winrt::put_abi(controller))));}}
};
static thread_local std::unique_ptr<ThreadQueue> thread_queue;
struct HostBackdropFlag {
 HWND hwnd;bool changed=false;
 explicit HostBackdropFlag(HWND value):hwnd(value){}
 // Attribute17 is set-only on the tested host. The owning application must
 // supply a window where this component exclusively owns that attribute.
 void Enable(){int yes=1;check_hresult(DwmSetWindowAttribute(hwnd,static_cast<DWMWINDOWATTRIBUTE>(17),&yes,sizeof(yes)));changed=true;}
 HRESULT Reset(){if(!changed||!IsWindow(hwnd)){changed=false;return S_OK;}int no=0;HRESULT hr=DwmSetWindowAttribute(hwnd,static_cast<DWMWINDOWATTRIBUTE>(17),&no,sizeof(no));if(SUCCEEDED(hr))changed=false;return hr;}
 ~HostBackdropFlag(){Reset();}
};
struct AeroFrame {
 HWND hwnd;DWORD thread;HostBackdropFlag flag;int width=0,height=0,top=0,edge=0;unsigned uploads=0;bool counted=false;unsigned strength=30;
 comp::Compositor compositor{nullptr};comp::Desktop::DesktopWindowTarget target{nullptr};comp::ContainerVisual root{nullptr};comp::CompositionBackdropBrush backdrop{nullptr};
 std::array<comp::SpriteVisual,4> regions{{nullptr,nullptr,nullptr,nullptr}};comp::SpriteVisual overlay{nullptr};comp::CompositionDrawingSurface surface{nullptr};comp::CompositionGraphicsDevice graphics{nullptr};
 winrt::com_ptr<ID3D11Device> d3d;winrt::com_ptr<ID2D1Device> d2d;
 explicit AeroFrame(HWND window):hwnd(window),thread(GetCurrentThreadId()),flag(window){
  if(!IsWindow(hwnd)||GetWindowThreadProcessId(hwnd,nullptr)!=thread)winrt::throw_hresult(E_INVALIDARG);
 }
 void Initialize(){
  if(!thread_queue)thread_queue=std::make_unique<ThreadQueue>();
  flag.Enable();
  compositor=comp::Compositor();root=compositor.CreateContainerVisual();backdrop=compositor.CreateHostBackdropBrush();
  check_hresult(compositor.as<abi::Desktop::ICompositorDesktopInterop>()->CreateDesktopWindowTarget(hwnd,FALSE,reinterpret_cast<abi::Desktop::IDesktopWindowTarget**>(winrt::put_abi(target))));
  for(auto& region:regions){region=compositor.CreateSpriteVisual();region.Brush(backdrop);region.Opacity(strength/100.0f);root.Children().InsertAtTop(region);}
  overlay=compositor.CreateSpriteVisual();root.Children().InsertAtTop(overlay);target.Root(root);
  D3D_FEATURE_LEVEL feature;HRESULT hr=D3D11CreateDevice(nullptr,D3D_DRIVER_TYPE_HARDWARE,nullptr,D3D11_CREATE_DEVICE_BGRA_SUPPORT,nullptr,0,D3D11_SDK_VERSION,d3d.put(),&feature,nullptr);
  if(FAILED(hr))check_hresult(D3D11CreateDevice(nullptr,D3D_DRIVER_TYPE_WARP,nullptr,D3D11_CREATE_DEVICE_BGRA_SUPPORT,nullptr,0,D3D11_SDK_VERSION,d3d.put(),&feature,nullptr));
  auto dxgi=d3d.as<IDXGIDevice>();winrt::com_ptr<ID2D1Factory1> factory;check_hresult(D2D1CreateFactory(D2D1_FACTORY_TYPE_SINGLE_THREADED,__uuidof(ID2D1Factory1),nullptr,factory.put_void()));check_hresult(factory->CreateDevice(dxgi.get(),d2d.put()));
  check_hresult(compositor.as<abi::ICompositorInterop>()->CreateGraphicsDevice(d2d.get(),reinterpret_cast<abi::ICompositionGraphicsDevice**>(winrt::put_abi(graphics))));
  live_windows++;counted=true;
 }
 void CheckThread(){if(GetCurrentThreadId()!=thread)winrt::throw_hresult(RPC_E_WRONG_THREAD);}
 void SetStrength(unsigned percent){CheckThread();if(percent<5||percent>100)winrt::throw_hresult(E_INVALIDARG);for(auto& region:regions)region.Opacity(percent/100.0f);strength=percent;}
 void Resize(int w,int h,int caption,int border){CheckThread();if(w<1||h<1||w>16384||h>16384||caption<0||caption>h||border<0||border*2>w||border>h)winrt::throw_hresult(E_INVALIDARG);
  if(w!=width||h!=height){surface=graphics.CreateDrawingSurface({static_cast<float>(w),static_cast<float>(h)},winrt::Windows::Graphics::DirectX::DirectXPixelFormat::B8G8R8A8UIntNormalized,winrt::Windows::Graphics::DirectX::DirectXAlphaMode::Premultiplied);overlay.Brush(compositor.CreateSurfaceBrush(surface));overlay.Size({static_cast<float>(w),static_cast<float>(h)});width=w;height=h;}
  top=caption;edge=border;root.Size({static_cast<float>(w),static_cast<float>(h)});
  auto region=[&](unsigned i,int x,int y,int rw,int rh){regions[i].Offset(numerics::float3{static_cast<float>(x),static_cast<float>(y),0});regions[i].Size({static_cast<float>(rw),static_cast<float>(rh)});};
  region(0,0,0,w,caption);region(1,0,caption,border,h-caption);region(2,w-border,caption,border,h-caption);region(3,border,h-border,w-border*2,border);
 }
 void Upload(int x,int y,int w,int h,const void* pixels,int stride){CheckThread();if(!pixels||w<1||h<1||w>width||h>height||x<0||y<0||x>width-w||y>height-h||stride<w*4||stride>65536)winrt::throw_hresult(E_INVALIDARG);
  RECT update{x,y,x+w,y+h};POINT offset{};auto interop=surface.as<abi::ICompositionDrawingSurfaceInterop>();winrt::com_ptr<ID2D1DeviceContext> context;check_hresult(interop->BeginDraw(&update,__uuidof(ID2D1DeviceContext),context.put_void(),&offset));
  HRESULT result=S_OK;try{winrt::com_ptr<ID2D1Bitmap1> bitmap;D2D1_BITMAP_PROPERTIES1 properties{};properties.pixelFormat={DXGI_FORMAT_B8G8R8A8_UNORM,D2D1_ALPHA_MODE_PREMULTIPLIED};properties.dpiX=properties.dpiY=96;check_hresult(context->CreateBitmap(D2D1::SizeU(w,h),pixels,stride,&properties,bitmap.put()));context->SetTransform(D2D1::Matrix3x2F::Translation(static_cast<float>(offset.x-x),static_cast<float>(offset.y-y)));auto rect=D2D1::RectF(static_cast<float>(x),static_cast<float>(y),static_cast<float>(x+w),static_cast<float>(y+h));context->PushAxisAlignedClip(rect,D2D1_ANTIALIAS_MODE_ALIASED);context->Clear(D2D1::ColorF(0,0,0,0));context->DrawBitmap(bitmap.get(),rect,1,D2D1_INTERPOLATION_MODE_NEAREST_NEIGHBOR);context->PopAxisAlignedClip();}catch(...){result=winrt::to_hresult();}
  HRESULT end=interop->EndDraw();check_hresult(FAILED(result)?result:end);uploads++;
 }
 ~AeroFrame(){if(target){try{target.Root(nullptr);target.Close();}catch(...){}}target=nullptr;surface=nullptr;overlay=nullptr;for(auto& r:regions)r=nullptr;root=nullptr;backdrop=nullptr;graphics=nullptr;d2d=nullptr;d3d=nullptr;if(compositor){try{compositor.Close();}catch(...){}}compositor=nullptr;if(counted)live_windows--;}
};
extern "C" __declspec(dllexport) unsigned __cdecl DoomAeroApiVersion(){return 2;}
extern "C" __declspec(dllexport) HRESULT __cdecl DoomAeroSetStrength(void* handle,unsigned percent){if(!handle)return E_POINTER;try{static_cast<AeroFrame*>(handle)->SetStrength(percent);return S_OK;}catch(...){return winrt::to_hresult();}}
extern "C" __declspec(dllexport) HRESULT __cdecl DoomAeroInspectStrength(void* handle,unsigned* values,unsigned count){if(!handle||!values||count!=4)return E_INVALIDARG;try{auto frame=static_cast<AeroFrame*>(handle);frame->CheckThread();for(unsigned i=0;i<4;i++)values[i]=static_cast<unsigned>(frame->regions[i].Opacity()*100.0f+0.5f);return S_OK;}catch(...){return winrt::to_hresult();}}
extern "C" __declspec(dllexport) HRESULT __cdecl DoomAeroCreate(HWND hwnd,void** result){if(!result)return E_POINTER;*result=nullptr;try{auto frame=std::make_unique<AeroFrame>(hwnd);frame->Initialize();*result=frame.release();return S_OK;}catch(...){return winrt::to_hresult();}}
extern "C" __declspec(dllexport) HRESULT __cdecl DoomAeroResize(void* handle,int width,int height,int caption,int border){if(!handle)return E_POINTER;try{static_cast<AeroFrame*>(handle)->Resize(width,height,caption,border);return S_OK;}catch(...){return winrt::to_hresult();}}
extern "C" __declspec(dllexport) HRESULT __cdecl DoomAeroUpload(void* handle,int x,int y,int width,int height,const void* pixels,int stride){if(!handle)return E_POINTER;try{static_cast<AeroFrame*>(handle)->Upload(x,y,width,height,pixels,stride);return S_OK;}catch(...){return winrt::to_hresult();}}
extern "C" __declspec(dllexport) HRESULT __cdecl DoomAeroDestroy(void* handle){if(!handle)return S_OK;auto frame=static_cast<AeroFrame*>(handle);if(GetCurrentThreadId()!=frame->thread)return RPC_E_WRONG_THREAD;HRESULT hr=frame->flag.Reset();delete frame;return hr;}
extern "C" __declspec(dllexport) HRESULT __cdecl DoomAeroInspect(void* handle,unsigned* values,unsigned count){if(!handle||!values||count!=8)return E_INVALIDARG;try{auto f=static_cast<AeroFrame*>(handle);f->CheckThread();HWND window=nullptr;check_hresult(f->target.as<abi::Desktop::IDesktopWindowTargetInterop>()->get_Hwnd(&window));values[0]=window==f->hwnd;values[1]=f->root.Children().Count();values[2]=0;for(auto& r:f->regions)if(r.Brush().try_as<comp::CompositionBackdropBrush>())values[2]++;values[3]=f->uploads;values[4]=f->width;values[5]=f->height;values[6]=f->surface?1:0;values[7]=f->target.Root()==f->root;return S_OK;}catch(...){return winrt::to_hresult();}}
extern "C" __declspec(dllexport) unsigned __cdecl DoomAeroLiveWindows(){return live_windows.load();}
