# Bridge Builder Pseudocode

This document describes the logic in every script under `Assets/Scripts`.
It is written as pseudocode, so it focuses on what each script does rather than exact C# syntax.

## `Bar.cs`

### Purpose
Represents one bridge segment between two `Point` objects.
A bar can be either road or steel, has build/simulation limits, and stretches its visual object between its endpoints.

### Data
```text
BarType:
    Road
    Steel

maxLength = maximum allowed build length
stiffness = intended physics stiffness value
 damping = intended physics damping value
breakForce = force needed to break the simulation joint
renderers = renderers used for preview material changes
validPreviewMaterial = material shown when preview placement is allowed
invalidPreviewMaterial = material shown when preview placement is not allowed

startPoint = first endpoint
endPoint = second endpoint
type = Road or Steel
isPreview = true when this bar is only a temporary build preview
```

### Initialize
```text
FUNCTION Initialize(start, end, buildMode):
    startPoint = start
    endPoint = end

    IF buildMode is Steel:
        type = Steel
    ELSE:
        type = Road

    RefreshVisual()
END FUNCTION
```

### LateUpdate
```text
FUNCTION LateUpdate():
    IF this is not a preview AND both endpoints exist:
        RefreshVisual()
END FUNCTION
```

### Connects
```text
FUNCTION Connects(a, b):
    RETURN true if this bar connects a to b in either direction
END FUNCTION
```

### GetOtherPoint
```text
FUNCTION GetOtherPoint(point):
    IF point is startPoint:
        RETURN endPoint

    IF point is endPoint:
        RETURN startPoint

    RETURN null
END FUNCTION
```

### RefreshVisual
```text
FUNCTION RefreshVisual():
    IF either endpoint is missing:
        STOP

    RefreshVisual(startPoint position, endPoint position)
END FUNCTION
```

```text
FUNCTION RefreshVisual(a, b):
    delta = b - a

    IF delta is almost zero:
        STOP

    move this bar to the midpoint between a and b
    rotate this bar so its local right direction points along delta
    set this bar local X scale to the distance between a and b
END FUNCTION
```

### SetPreviewMode
```text
FUNCTION SetPreviewMode(preview):
    isPreview = preview
END FUNCTION
```

### UpdatePreview
```text
FUNCTION UpdatePreview(start, end, valid):
    RefreshVisual(start, end)

    IF preview renderers exist:
        IF valid:
            material = validPreviewMaterial
        ELSE:
            material = invalidPreviewMaterial

        IF material exists:
            FOR each renderer:
                assign material to renderer
END FUNCTION
```

## `BridgeBuilder.cs`

### Purpose
Handles player bridge-building input.
It places points on a grid, connects points with road or steel bars, shows a preview bar, switches tools, and starts/stops simulation.

### Data
```text
BuildMode:
    Road
    Steel
    Delete

buildCamera = camera used for mouse raycasts
bridgeSimulator = simulation controller
pointLayerMask = layer used to click existing points
buildPanelLayerMask = layer used to click the build plane

pointPrefab = point object to spawn
roadBarPrefab = road bar object to spawn
steelBarPrefab = steel bar object to spawn

pointParent = parent transform for new points
barParent = parent transform for new bars

gridSize = spacing between build grid positions
currentMode = currently selected tool

pointsByGrid = dictionary from grid coordinate to Point
bars = list of bars created by the builder

selectedPoint = first endpoint selected by the player
previewBar = temporary bar shown before placement
previewEndPoint = currently unused preview endpoint field
```

### Awake
```text
FUNCTION Awake():
    IF buildCamera is missing:
        buildCamera = main camera

    CacheExistingPoints()
END FUNCTION
```

### Update
```text
FUNCTION Update():
    IF Space was pressed AND bridgeSimulator exists:
        IF simulation is running:
            stop simulation
        ELSE:
            cancel current point selection
            start simulation

    IF simulation is running:
        hide preview bar
        STOP

    IF buildCamera is missing:
        STOP

    HandleModeSwitch()

    IF left mouse button was pressed:
        HandleLeftClick()

    IF right mouse button was pressed:
        CancelSelection()

    UpdatePreviewBar()
END FUNCTION
```

### HandleModeSwitch
```text
FUNCTION HandleModeSwitch():
    IF key 1 pressed:
        currentMode = Road

    IF key 2 pressed:
        currentMode = Steel

    IF key 3 pressed:
        currentMode = Delete
END FUNCTION
```

### HandleLeftClick
```text
FUNCTION HandleLeftClick():
    clickedPoint = TryGetClickedPoint()

    IF currentMode is Delete:
        IF clickedPoint exists:
            DeletePointOrConnection(clickedPoint)
        STOP

    IF clickedPoint exists:
        HandlePointClicked(clickedPoint)
        STOP

    IF mouse is not over build panel:
        STOP

    gridPosition = mouse grid position
    point = GetOrCreatePoint(gridPosition)
    HandlePointClicked(point)
END FUNCTION
```

### GetOrCreatePoint
```text
FUNCTION GetOrCreatePoint(gridPosition):
    IF pointsByGrid already contains gridPosition:
        RETURN existing point

    worldPosition = gridPosition multiplied by gridSize
    create new point prefab at worldPosition
    add new point to pointsByGrid
    RETURN new point
END FUNCTION
```

### TryGetMouseGridPosition
```text
FUNCTION TryGetMouseGridPosition(OUT gridPosition):
    shoot ray from camera through mouse position

    IF ray does not hit build panel:
        RETURN false

    gridPosition.x = hit x position divided by gridSize, rounded to nearest int
    gridPosition.y = hit y position divided by gridSize, rounded to nearest int
    RETURN true
END FUNCTION
```

### SnapToGrid
```text
FUNCTION SnapToGrid(worldPosition):
    x = worldPosition.x rounded to nearest grid position
    y = worldPosition.y rounded to nearest grid position
    RETURN vector(x, y, 0)
END FUNCTION
```

### DeletePointOrConnection
```text
FUNCTION DeletePointOrConnection(point):
    currently empty
    intended future behavior: remove a point or one of its bar connections
END FUNCTION
```

### HandlePointClicked
```text
FUNCTION HandlePointClicked(point):
    IF no point is selected:
        selectedPoint = point
        STOP

    IF selectedPoint is the same point:
        CancelSelection()
        STOP

    CreateBar(selectedPoint, point, currentMode)
    CancelSelection()
END FUNCTION
```

### CreateBar
```text
FUNCTION CreateBar(a, b, mode):
    IF CanCreateBar(a, b, mode) is false:
        STOP

    IF mode is Steel:
        prefab = steelBarPrefab
    ELSE:
        prefab = roadBarPrefab

    create bar from prefab under barParent
    initialize bar with endpoints and build mode

    add bar to builder bar list
    register bar with point a
    register bar with point b
END FUNCTION
```

### TryGetClickedPoint
```text
FUNCTION TryGetClickedPoint():
    shoot ray from camera through mouse position

    IF ray hits point layer:
        RETURN Point component on hit collider

    RETURN null
END FUNCTION
```

### CancelSelection
```text
FUNCTION CancelSelection():
    selectedPoint = null
    HidePreviewBar()
END FUNCTION
```

### CacheExistingPoints
```text
FUNCTION CacheExistingPoints():
    find all Point objects in the scene

    FOR each point:
        convert point world position to rounded grid coordinate

        IF dictionary does not already contain that grid coordinate:
            add point to pointsByGrid
END FUNCTION
```

### CanCreateBar
```text
FUNCTION CanCreateBar(a, b, mode):
    IF either endpoint is missing OR both endpoints are the same:
        RETURN false

    IF point a already has a connection to point b:
        RETURN false

    IF mode is Steel:
        prefab = steelBarPrefab
    ELSE:
        prefab = roadBarPrefab

    IF prefab is missing:
        RETURN false

    distance = distance between endpoint positions
    RETURN true if distance is less than or equal to prefab max length
END FUNCTION
```

### UpdatePreviewBar
```text
FUNCTION UpdatePreviewBar():
    IF no point is selected OR current mode is Delete:
        HidePreviewBar()
        STOP

    hoveredPoint = TryGetClickedPoint()

    IF hoveredPoint exists AND is not selectedPoint:
        endPosition = hoveredPoint position
    ELSE IF mouse is over build panel:
        endPosition = mouse world position snapped to grid
    ELSE:
        HidePreviewBar()
        STOP

    ShowPreviewBar(endPosition)
END FUNCTION
```

### TryGetMouseWorldPosition
```text
FUNCTION TryGetMouseWorldPosition(OUT worldPosition):
    shoot ray from camera through mouse position

    IF ray does not hit build panel:
        RETURN false

    worldPosition = hit point
    RETURN true
END FUNCTION
```

### ShowPreviewBar
```text
FUNCTION ShowPreviewBar(endPosition):
    IF previewBar does not exist:
        IF current mode is Steel:
            prefab = steelBarPrefab
        ELSE:
            prefab = roadBarPrefab

        IF prefab is missing:
            STOP

        create preview bar from prefab
        mark preview bar as preview

    distance = distance from selectedPoint to endPosition
    valid = distance is less than or equal to previewBar max length
    update preview bar using selectedPoint position, endPosition, and valid state
END FUNCTION
```

### GetAllPoints
```text
FUNCTION GetAllPoints():
    find all Point objects in the scene
    create empty list of unique points
    create empty set of seen instance IDs

    FOR each point:
        IF point is missing:
            skip it

        IF point instance ID has not been seen:
            add point to unique list
            mark instance ID as seen

    RETURN unique points as array
END FUNCTION
```

### GetAllBars
```text
FUNCTION GetAllBars():
    find all Bar objects in the scene
    create empty list of valid bars
    create empty set of seen instance IDs

    FOR each bar:
        IF bar is missing OR not initialized OR is preview:
            skip it

        IF bar instance ID has not been seen:
            add bar to valid list
            mark instance ID as seen

    RETURN valid bars as array
END FUNCTION
```

### HidePreviewBar
```text
FUNCTION HidePreviewBar():
    IF previewBar exists:
        destroy previewBar object
        previewBar = null
END FUNCTION
```

## `BridgeSimulator.cs`

### Purpose
Creates a temporary physics version of the editable bridge.
The editable bridge is hidden while simulation runs, then restored when simulation stops.

### Data
```text
bridgeBuilder = source of build-mode points and bars
simulationRoot = parent for runtime simulation objects

simulationNodePrefab = optional prefab for runtime nodes
simulationLinkPrefab = optional prefab for runtime links
roadVisualPrefab = optional road visual used during simulation
steelVisualPrefab = optional steel visual used during simulation

defaultNodeMass = mass assigned to dynamic nodes
gravity = Physics2D gravity used during simulation

applyTestLoad = whether to apply an extra downward test force
loadTestPoint = world position used to choose nearest road
loadForce = force amount
maxLoadDistance = maximum distance from load point to a road segment

runtimeNodes = dictionary from build Point to SimulationNode
spawnedObjects = all objects created for the simulation
hiddenRenderers = renderer enabled states before hiding build bridge
hiddenColliders = 3D collider enabled states before hiding build bridge
hiddenColliders2D = 2D collider enabled states before hiding build bridge
previousGravity = Physics2D gravity before simulation
gravityCached = whether previousGravity has been saved
IsSimulating = whether simulation is active
```

### Awake
```text
FUNCTION Awake():
    IF bridgeBuilder is missing:
        find first BridgeBuilder in scene
END FUNCTION
```

### FixedUpdate
```text
FUNCTION FixedUpdate():
    IF not simulating OR test load is disabled OR load test point missing OR bridge builder missing:
        STOP

    ApplyLoadToNearestRoad(loadTestPoint position)
END FUNCTION
```

### StartSimulation
```text
FUNCTION StartSimulation():
    IF already simulating:
        STOP

    IF bridgeBuilder is missing:
        log warning
        STOP

    EnsureSimulationRoot()
    CacheAndApplyPhysicsSettings()

    points = bridgeBuilder.GetAllPoints()
    bars = bridgeBuilder.GetAllBars()

    HideBuildBridge(points, bars)
    CreateRuntimeNodes(points)
    CreateRuntimeLinks(bars)

    IsSimulating = true
END FUNCTION
```

### StopSimulation
```text
FUNCTION StopSimulation():
    IF not simulating:
        STOP

    FOR each spawned object in reverse order:
        IF object exists:
            destroy it

    clear spawnedObjects
    clear runtimeNodes
    ShowBuildBridge()
    RestorePhysicsSettings()
    IsSimulating = false
END FUNCTION
```

### EnsureSimulationRoot
```text
FUNCTION EnsureSimulationRoot():
    IF simulationRoot already exists:
        STOP

    create new GameObject named SimulationRoot
    simulationRoot = its transform
END FUNCTION
```

### CreateRuntimeNodes
```text
FUNCTION CreateRuntimeNodes(points):
    FOR each point:
        IF point is missing:
            skip it

        IF runtimeNodes already contains point:
            skip it

        IF simulationNodePrefab exists:
            instantiate prefab at point position under simulationRoot
        ELSE:
            create empty GameObject named after point
            parent it under simulationRoot
            set its position to point position
            add SimulationNode component

        initialize node with source point and default mass
        add point-to-node mapping to runtimeNodes
        add node object to spawnedObjects
END FUNCTION
```

### CreateRuntimeLinks
```text
FUNCTION CreateRuntimeLinks(bars):
    FOR each bar:
        IF bar is missing OR not initialized:
            skip it

        startPoint = bar start point
        endPoint = bar end point

        IF either point is missing:
            skip it

        IF runtime node for either point is missing:
            skip it

        IF simulationLinkPrefab exists:
            instantiate prefab under simulationRoot
        ELSE:
            create empty GameObject named after bar
            parent it under simulationRoot
            add SimulationLink component

        initialize link with source bar and endpoint nodes

        IF bar type is Steel:
            visualPrefab = steelVisualPrefab
        ELSE:
            visualPrefab = roadVisualPrefab

        set link visual prefab
        add link object to spawnedObjects
END FUNCTION
```

### ApplyLoadToNearestRoad
```text
FUNCTION ApplyLoadToNearestRoad(worldPosition):
    bars = bridgeBuilder.GetAllBars()
    nearestBar = null
    nearestDistance = infinity
    loadPosition = worldPosition as Vector2

    FOR each bar:
        IF bar is missing OR not initialized OR bar is not Road:
            skip it

        start = bar start point position
        end = bar end point position
        nearestPoint = closest point on bar segment to loadPosition
        distance = distance from loadPosition to nearestPoint

        IF distance is smaller than nearestDistance:
            nearestDistance = distance
            nearestBar = bar

    IF nearestBar is missing OR nearestDistance is greater than maxLoadDistance:
        STOP

    IF runtime nodes for nearestBar endpoints are missing:
        STOP

    segment = end point position - start point position

    IF segment length is almost zero:
        STOP

    t = normalized position of loadPosition along segment, clamped from 0 to 1
    downwardForce = Vector2 down multiplied by loadForce

    IF start node is dynamic:
        apply downwardForce multiplied by (1 - t) to start node

    IF end node is dynamic:
        apply downwardForce multiplied by t to end node
END FUNCTION
```

### GetClosestPointOnSegment
```text
FUNCTION GetClosestPointOnSegment(segmentStart, segmentEnd, point):
    segment = segmentEnd - segmentStart

    IF segment length is almost zero:
        RETURN segmentStart

    t = dot(point - segmentStart, segment) divided by squared segment length
    clamp t between 0 and 1
    RETURN segmentStart + segment * t
END FUNCTION
```

### CacheAndApplyPhysicsSettings
```text
FUNCTION CacheAndApplyPhysicsSettings():
    IF gravity has not been cached:
        previousGravity = current Physics2D gravity
        gravityCached = true

    Physics2D gravity = configured simulation gravity
END FUNCTION
```

### RestorePhysicsSettings
```text
FUNCTION RestorePhysicsSettings():
    IF gravity was not cached:
        STOP

    Physics2D gravity = previousGravity
END FUNCTION
```

### HideBuildBridge
```text
FUNCTION HideBuildBridge(points, bars):
    clear hidden renderer and collider state lists

    FOR each point:
        IF point exists:
            cache and disable all child renderers
            cache and disable all child 3D colliders
            cache and disable all child 2D colliders

    FOR each bar:
        IF bar exists:
            cache and disable all child renderers
            cache and disable all child 3D colliders
            cache and disable all child 2D colliders
END FUNCTION
```

### ShowBuildBridge
```text
FUNCTION ShowBuildBridge():
    FOR each saved renderer state:
        IF renderer still exists:
            restore previous enabled value

    FOR each saved 3D collider state:
        IF collider still exists:
            restore previous enabled value

    FOR each saved 2D collider state:
        IF collider still exists:
            restore previous enabled value

    clear hidden renderer and collider state lists
END FUNCTION
```

### CacheAndDisable Renderers
```text
FUNCTION CacheAndDisable(renderers):
    FOR each renderer:
        IF renderer exists:
            save renderer and current enabled value
            disable renderer
END FUNCTION
```

### CacheAndDisable 3D Colliders
```text
FUNCTION CacheAndDisable(colliders):
    FOR each collider:
        IF collider exists:
            save collider and current enabled value
            disable collider
END FUNCTION
```

### CacheAndDisable 2D Colliders
```text
FUNCTION CacheAndDisable(colliders2D):
    FOR each collider2D:
        IF collider2D exists:
            save collider2D and current enabled value
            disable collider2D
END FUNCTION
```

### RendererState / ColliderState / Collider2DState
```text
STRUCT State:
    component reference
    whether component was enabled before simulation
END STRUCT
```

## `GridOverlay.cs`

### Purpose
Keeps a grid plane in front of an orthographic camera and scales it to cover the full camera view.

### Data
```text
targetCamera = camera the grid should follow
distanceFromCamera = how far in front of the camera the grid should sit
```

### LateUpdate
```text
FUNCTION LateUpdate():
    IF targetCamera is missing:
        STOP

    set grid position to camera position plus camera forward direction multiplied by distanceFromCamera
    set grid rotation to camera rotation

    height = camera orthographic size multiplied by 2
    width = height multiplied by camera aspect ratio

    set grid scale to (width, height, 1)
END FUNCTION
```

## `Point.cs`

### Purpose
Represents a build-mode bridge node.
A point can be an anchor, stores its connected bars, and can snap itself to whole-number positions in edit mode.

### Data
```text
isAnchor = whether this point should become static during simulation
connectedBars = bars attached to this point
Runtime = if false, point snaps to integer coordinates while editing
```

### Update
```text
FUNCTION Update():
    IF Runtime is false:
        IF transform changed:
            clear transform changed flag
            round transform position to nearest integer coordinates
END FUNCTION
```

### HasConnectionTo
```text
FUNCTION HasConnectionTo(other):
    FOR each bar in connectedBars:
        IF bar exists AND bar connects this point to other:
            RETURN true

    RETURN false
END FUNCTION
```

### RegisterBar
```text
FUNCTION RegisterBar(bar):
    IF connectedBars does not already contain bar:
        add bar to connectedBars
END FUNCTION
```

### UnregisterBar
```text
FUNCTION UnregisterBar(bar):
    remove bar from connectedBars
END FUNCTION
```

## `SimulationLink.cs`

### Purpose
Represents one runtime physics link between two simulation nodes.
It creates a `DistanceJoint2D` constraint and keeps a visual line or prefab stretched between the moving nodes.

### Data
```text
sourceBar = build-mode bar this link came from
distanceJoint = physics constraint connecting the endpoint rigidbodies
lineRenderer = fallback runtime visual
startNode = first simulation endpoint
endNode = second simulation endpoint
restLength = original distance between endpoints
visualZ = z position used for line rendering
visualRoot = parent for optional prefab visual
```

### Initialize
```text
FUNCTION Initialize(bar, start, end):
    sourceBar = bar
    startNode = start
    endNode = end
    restLength = distance between start and end positions
    visualZ = 0

    CreateConstraint(bar, start, end)

    create child object named Visual
    visualRoot = child transform

    CreateVisual()
    UpdateVisual()
END FUNCTION
```

### SetVisualPrefab
```text
FUNCTION SetVisualPrefab(prefab):
    IF prefab is missing OR visualRoot is missing:
        IF lineRenderer exists:
            enable lineRenderer
        STOP

    instantiate prefab as child of visualRoot
    reset prefab local position and rotation

    remove any Bar components from visual instance
    remove any Point components from visual instance
    remove any 3D Collider components from visual instance
    remove any 2D Collider components from visual instance

    IF lineRenderer exists:
        disable lineRenderer
END FUNCTION
```

### LateUpdate
```text
FUNCTION LateUpdate():
    UpdateVisual()
END FUNCTION
```

### OnDestroy
```text
FUNCTION OnDestroy():
    IF distanceJoint exists:
        destroy distanceJoint
END FUNCTION
```

### CreateVisual
```text
FUNCTION CreateVisual():
    IF this object has no LineRenderer:
        add LineRenderer

    set lineRenderer to world-space mode
    set lineRenderer to use two positions
    disable shadows
    set start and end width
    align line to camera view
    enable lineRenderer

    IF sourceBar has a Renderer:
        copy sourceBar material to lineRenderer
END FUNCTION
```

### UpdateVisual
```text
FUNCTION UpdateVisual():
    IF lineRenderer missing OR either node missing:
        STOP

    startPosition = start node position
    endPosition = end node position
    move this object to midpoint between startPosition and endPosition

    delta = endPosition - startPosition

    IF delta is not almost zero:
        angle = angle of delta in degrees
        rotate this object around Z by angle

    set startPosition.z and endPosition.z to visualZ

    IF visualRoot exists:
        scale visualRoot X by delta length

    set lineRenderer first position to startPosition
    set lineRenderer second position to endPosition
END FUNCTION
```

### CreateConstraint
```text
FUNCTION CreateConstraint(bar, start, end):
    add DistanceJoint2D to start node object
    disable automatic distance configuration
    connect joint to end node rigidbody
    set local anchors to zero
    set joint distance to restLength
    make joint enforce exact distance instead of max-only distance
    disable collision between connected bodies
    set joint break force to bar break force
END FUNCTION
```

## `SimulationNode.cs`

### Purpose
Runtime physics version of a build-mode `Point`.
It ensures the node has a `Rigidbody2D` and `CircleCollider2D`, then configures it as static or dynamic.

### Data
```text
sourcePoint = build-mode point this node came from
cachedRigidbody = Rigidbody2D used during simulation
cachedCollider = CircleCollider2D used during simulation
```

### Initialize
```text
FUNCTION Initialize(point, mass):
    sourcePoint = point

    cachedRigidbody = existing Rigidbody2D on this object
    IF cachedRigidbody is missing:
        add Rigidbody2D

    cachedCollider = existing CircleCollider2D on this object
    IF cachedCollider is missing:
        add CircleCollider2D

    set collider radius to 0.15
    set rigidbody mass to mass
    set rigidbody gravity scale to 1
    set rigidbody linear damping to 0.2
    set rigidbody angular damping to 0.2
    set rigidbody interpolation to Interpolate
    set rigidbody collision detection to Continuous

    IF sourcePoint exists AND sourcePoint is an anchor:
        set rigidbody body type to Static
    ELSE:
        set rigidbody body type to Dynamic
END FUNCTION
```

