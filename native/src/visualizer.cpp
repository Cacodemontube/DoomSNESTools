// The plasma is a texture in the form's own composition tree. There is no
// overlay HWND to activate, move above a dialog or intercept input.
#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include <windows.h>
#include <d3d11.h>
#include <dcomp.h>
#include <wrl/client.h>
#include <memory>
#include <new>
#include <atomic>

namespace {
using Microsoft::WRL::ComPtr;
constexpr int texWidth = 128, texHeight = 80;
std::atomic<unsigned> live{0};

void require(HRESULT hr) { if (FAILED(hr)) throw hr; }
void validate(bool ok) { if (!ok) throw E_INVALIDARG; }

struct Device {
    ComPtr<ID3D11Device> d3d;
    ComPtr<ID3D11DeviceContext> context;
    ComPtr<IDCompositionDevice> compositor;
    bool software = false;

    Device() {
        auto create = [&](D3D_DRIVER_TYPE type) {
            return D3D11CreateDevice(nullptr, type, nullptr, D3D11_CREATE_DEVICE_BGRA_SUPPORT,
                nullptr, 0, D3D11_SDK_VERSION, d3d.ReleaseAndGetAddressOf(), nullptr,
                context.ReleaseAndGetAddressOf());
        };
        if (FAILED(create(D3D_DRIVER_TYPE_HARDWARE))) {
            require(create(D3D_DRIVER_TYPE_WARP));
            software = true;
        }
        ComPtr<IDXGIDevice> dxgi;
        require(d3d.As(&dxgi));
        require(DCompositionCreateDevice(dxgi.Get(), IID_PPV_ARGS(&compositor)));
    }

    ComPtr<IDCompositionVisual> visual() {
        ComPtr<IDCompositionVisual> v;
        require(compositor->CreateVisual(&v));
        return v;
    }

    ComPtr<IDCompositionSurface> surface(UINT width, UINT height) {
        ComPtr<IDCompositionSurface> s;
        require(compositor->CreateSurface(width, height, DXGI_FORMAT_B8G8R8A8_UNORM,
                                          DXGI_ALPHA_MODE_PREMULTIPLIED, &s));
        return s;
    }

    void upload(IDCompositionSurface* destination, UINT width, UINT height, const void* bgra, int stride) {
        validate(destination && bgra && stride >= int(width * 4) && stride <= 65536);
        POINT offset{};
        ComPtr<IDXGISurface> surface;
        require(destination->BeginDraw(nullptr, IID_PPV_ARGS(&surface), &offset));
        // The returned texture can be a subregion of a shared allocation.
        ComPtr<ID3D11Texture2D> texture;
        HRESULT hr = surface.As(&texture);
        if (SUCCEEDED(hr)) {
            D3D11_TEXTURE2D_DESC desc{};
            texture->GetDesc(&desc);
            if (offset.x < 0 || offset.y < 0 || UINT(offset.x) + width > desc.Width ||
                UINT(offset.y) + height > desc.Height) {
                hr = E_BOUNDS;
            } else {
                D3D11_BOX area{UINT(offset.x), UINT(offset.y), 0,
                               UINT(offset.x) + width, UINT(offset.y) + height, 1};
                context->UpdateSubresource(texture.Get(), 0, &area, bgra, stride, 0);
            }
        }
        texture.Reset();
        surface.Reset();
        const HRESULT end = destination->EndDraw();
        require(hr);
        require(end);
    }
};

// Share the device while a target is active. The theme picker can keep only
// the device warm for repeated live previews. No scene, HWND or texture
// survives the switch to another theme.
thread_local std::weak_ptr<Device> shared;
thread_local std::shared_ptr<Device> previewDevice;
struct Scene {
    HWND owner;
    DWORD thread;
    std::shared_ptr<Device> device;
    ComPtr<IDCompositionTarget> target;
    ComPtr<IDCompositionSurface> plasma;
    ComPtr<IDCompositionSurface> art;
    ComPtr<IDCompositionVisual> root;
    int width = 0, height = 0;
    unsigned frames = 0, layouts = 0;
    bool showing = false;
    explicit Scene(HWND hwnd) : owner(hwnd), thread(GetCurrentThreadId()), device(shared.lock()) {
        validate(IsWindow(owner) && GetWindowThreadProcessId(owner, nullptr) == thread);
        if (!device) shared = device = std::make_shared<Device>();
        // "topmost" here only means above this HWND's child controls. This
        // target cannot cover a different top-level window or take focus.
        require(device->compositor->CreateTargetForHwnd(hwnd, TRUE, &target));
        plasma = device->surface(texWidth, texHeight);
        ++live;
    }
    void checkThread() const {
        if (GetCurrentThreadId() != thread) throw RPC_E_WRONG_THREAD;
    }
    void clear() {
        checkThread();
        if (!showing) return;
        require(target->SetRoot(nullptr));
        require(device->compositor->Commit());
        showing = false;
    }
    ~Scene() {
        if (showing) {
            target->SetRoot(nullptr);
            device->compositor->Commit();
        }
        --live;
    }

    // The full-size layer contains the panel tint and text. Upload it only on
    // layout changes. The clips are disjoint visible regions, with native
    // controls removed; each samples the same aligned low-resolution surface.
    void layout(int w, int h, const void* pixels, int stride, const RECT* visible, int count) {
        checkThread();
        validate(w > 0 && h > 0 && w <= 16384 && h <= 16384 &&
                 count >= 0 && count <= 16384 && (count == 0 || visible));
        auto nextRoot = device->visual();
        auto nextArt = (width == w && height == h) ? art : device->surface(w, h);
        device->upload(nextArt.Get(), w, h, pixels, stride);
        auto labels = device->visual();
        require(labels->SetContent(nextArt.Get()));
        require(nextRoot->AddVisual(labels.Get(), TRUE, nullptr));
        const D2D_MATRIX_3X2_F scale{float(w) / texWidth, 0, 0, float(h) / texHeight, 0, 0};
        for (int i = 0; i < count; ++i) {
            const RECT& r = visible[i];
            validate(r.left >= 0 && r.top >= 0 && r.right <= w && r.bottom <= h &&
                     r.right > r.left && r.bottom > r.top);
            auto clip = device->visual();
            auto tile = device->visual();
            require(clip->SetClip(D2D_RECT_F{float(r.left), float(r.top), float(r.right), float(r.bottom)}));
            require(tile->SetBitmapInterpolationMode(DCOMPOSITION_BITMAP_INTERPOLATION_MODE_LINEAR));
            require(tile->SetBorderMode(DCOMPOSITION_BORDER_MODE_HARD));
            require(tile->SetTransform(scale));
            require(tile->SetContent(plasma.Get()));
            require(clip->AddVisual(tile.Get(), TRUE, nullptr));
            // Use an explicit sibling so the opaque plasma always stays
            // behind the static text and tint.
            require(nextRoot->AddVisual(clip.Get(), FALSE, labels.Get()));
        }
        require(target->SetRoot(nextRoot.Get()));
        root = nextRoot;
        art = nextArt;
        width = w;
        height = h;
        showing = true;
        ++layouts;
    }
    void present(const void* pixels, int stride) {
        checkThread();
        validate(showing);
        device->upload(plasma.Get(), texWidth, texHeight, pixels, stride);
        require(device->compositor->Commit());
        ++frames;
        if ((frames & 63) == 0) require(device->d3d->GetDeviceRemovedReason());
    }
};

template<typename F> HRESULT guarded(F action) noexcept {
    try { action(); return S_OK; }
    catch (HRESULT hr) { return hr; }
    catch (std::bad_alloc const&) { return E_OUTOFMEMORY; }
    catch (...) { return E_FAIL; }
}
}

#define API extern "C" __declspec(dllexport) HRESULT __cdecl
API DoomVisualizerPreviewDevice(BOOL retain) {
    if (retain) previewDevice = shared.lock();
    else previewDevice.reset();
    return S_OK;
}
API DoomVisualizerCreate(HWND window, Scene** result) {
    if (!result) return E_POINTER;
    *result = nullptr;
    return guarded([&]{ *result = new Scene(window); });
}
API DoomVisualizerLayout(Scene* scene, int w, int h, const void* pixels, int stride,
                         const RECT* rects, int count) {
    if (!scene) return E_POINTER;
    return guarded([&]{ scene->layout(w, h, pixels, stride, rects, count); });
}
API DoomVisualizerPresent(Scene* scene, const void* pixels, int stride) {
    if (!scene) return E_POINTER;
    return guarded([&]{ scene->present(pixels, stride); });
}
API DoomVisualizerHide(Scene* scene) {
    if (!scene) return E_POINTER;
    return guarded([&]{ scene->clear(); });
}
API DoomVisualizerInspect(Scene* scene, unsigned* info, int count) {
    if (!scene || !info || count != 5) return E_INVALIDARG;
    return guarded([&]{
        scene->checkThread();
        info[0] = scene->device->software;
        info[1] = scene->frames;
        info[2] = scene->layouts;
        info[3] = scene->showing;
        info[4] = live.load();
    });
}
API DoomVisualizerDestroy(Scene* scene) {
    if (!scene) return S_OK;
    return guarded([&]{ scene->checkThread(); delete scene; });
}
