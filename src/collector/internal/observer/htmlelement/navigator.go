package htmlelement

import (
	"context"

	"github.com/antchfx/htmlquery"
	"github.com/antchfx/xpath"
)

// navigator stops an XPath evaluation when ctx is done. The library has no
// cancellation of its own, and a nested expression may run for hours.
type navigator struct {
	*htmlquery.NodeNavigator
	ctx context.Context
}

// searchCancelled is the panic value used to leave the library. It is recovered in findElement.
type searchCancelled struct{ err error }

func (n *navigator) check() {
	if err := n.ctx.Err(); err != nil {
		panic(searchCancelled{err: err})
	}
}

func (n *navigator) Copy() xpath.NodeNavigator {
	n.check()
	inner := *n.NodeNavigator
	return &navigator{NodeNavigator: &inner, ctx: n.ctx}
}

func (n *navigator) MoveTo(other xpath.NodeNavigator) bool {
	target, ok := other.(*navigator)
	return ok && n.NodeNavigator.MoveTo(target.NodeNavigator)
}

func (n *navigator) MoveToChild() bool {
	n.check()
	return n.NodeNavigator.MoveToChild()
}

func (n *navigator) MoveToNext() bool {
	n.check()
	return n.NodeNavigator.MoveToNext()
}
