`timescale 1ns/1ps
module hdlgen_cic_demo_tb;
    reg clk=0, rst=1, in_valid=0; reg signed [15:0] x=0; wire out_valid; wire signed [21:0] y;
    always #5 clk = ~clk;
    hdlgen_cic_demo dut(.clk(clk),.rst(rst),.in_valid(in_valid),.x(x),.out_valid(out_valid),.y(y));
    integer errors = 0, out_idx = 0;
    initial begin repeat(2) @(posedge clk); rst = 0;
        @(negedge clk); in_valid = 1; x = 10; @(posedge clk); #1;
        @(negedge clk); in_valid = 1; x = 10; @(posedge clk); #1;
        @(negedge clk); in_valid = 1; x = 10; @(posedge clk); #1;
        @(negedge clk); in_valid = 1; x = 10; @(posedge clk); #1;
        if (!out_valid || y !== 200) errors = errors + 1;
        @(negedge clk); in_valid = 1; x = 10; @(posedge clk); #1;
        @(negedge clk); in_valid = 1; x = 10; @(posedge clk); #1;
        @(negedge clk); in_valid = 1; x = 10; @(posedge clk); #1;
        @(negedge clk); in_valid = 1; x = 10; @(posedge clk); #1;
        if (!out_valid || y !== 600) errors = errors + 1;
        @(negedge clk); in_valid = 1; x = 10; @(posedge clk); #1;
        @(negedge clk); in_valid = 1; x = 10; @(posedge clk); #1;
        @(negedge clk); in_valid = 1; x = 10; @(posedge clk); #1;
        @(negedge clk); in_valid = 1; x = 10; @(posedge clk); #1;
        if (!out_valid || y !== 640) errors = errors + 1;
        if (errors == 0) $display("PASS: hdlgen_cic_demo"); else $fatal(1); $finish; end
endmodule
