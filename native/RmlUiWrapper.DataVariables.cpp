#include "ManagedVariable.h"
#include "InteropExceptions.h"

#include <RmlUi/Core/DataModelHandle.h>
#include <RmlUi/Core/DataVariable.h>
#include <unordered_map>

namespace {
enum Operation { Read, Write, Count, Child, Members };

class ManagedVariableTree;

class ManagedVariableNode final : public Rml::VariableDefinition {
public:
    ManagedVariableNode(ManagedVariableTree& tree, Rml::DataVariableType kind, int id)
        : VariableDefinition(kind), tree(tree), id(id) {}

    bool Get(void*, Rml::Variant& value) override;
    bool Set(void*, const Rml::Variant& value) override;
    int Size(void*) override;
    Rml::DataVariable Child(void*, const Rml::DataAddressEntry& address) override;
    Rml::StringList ReflectMemberNames() override;

private:
    ManagedVariableTree& tree;
    int id;
};

class ManagedVariableTree {
public:
    explicit ManagedVariableTree(RmlUiVariableCallback callback) : callback(callback) {}

    Rml::DataVariable Variable(int id, int kind) {
        if (id <= 0 || !IsManagedVariableKind(kind)) return {};
        auto& node = nodes[id];
        if (!node)
            node = std::make_unique<ManagedVariableNode>(*this, static_cast<Rml::DataVariableType>(kind), id);
        return {node.get(), node.get()};
    }

    RmlUiVariableCallback callback;

private:
    std::unordered_map<int, std::unique_ptr<ManagedVariableNode>> nodes;
};

bool ManagedVariableNode::Get(void*, Rml::Variant& value) {
    return tree.callback(Read, id, nullptr, -1, &value, nullptr) != 0;
}

bool ManagedVariableNode::Set(void*, const Rml::Variant& value) {
    return tree.callback(Write, id, nullptr, -1, const_cast<Rml::Variant*>(&value), nullptr) != 0;
}

int ManagedVariableNode::Size(void*) {
    return tree.callback(Count, id, nullptr, -1, nullptr, nullptr);
}

Rml::DataVariable ManagedVariableNode::Child(void*, const Rml::DataAddressEntry& address) {
    if (Type() == Rml::DataVariableType::Array && address.index < 0 && address.name == "size")
        return Rml::MakeLiteralIntVariable(Size(nullptr));
    int kind = -1;
    const int child = tree.callback(Operation::Child, id, address.name.c_str(), address.index, nullptr, &kind);
    return tree.Variable(child, kind);
}

Rml::StringList ManagedVariableNode::ReflectMemberNames() {
    Rml::StringList names;
    tree.callback(Members, id, nullptr, -1, &names, nullptr);
    return names;
}
}

bool IsManagedVariableKind(int kind) {
    return kind >= static_cast<int>(Rml::DataVariableType::Scalar)
        && kind <= static_cast<int>(Rml::DataVariableType::Struct);
}

std::shared_ptr<void> BindManagedVariable(Rml::DataModelConstructor& model, const char* name,
    int root_kind, RmlUiVariableCallback callback) {
    auto tree = std::make_shared<ManagedVariableTree>(callback);
    if (!model.BindCustomDataVariable(name, tree->Variable(1, root_kind))) return {};
    return tree;
}

void RmlUi_Variable_AddMemberName(void* names, const char* name) {
    RMLUI_TRY
    if (names && name) static_cast<Rml::StringList*>(names)->emplace_back(name);
    RMLUI_CATCH_VOID
}
